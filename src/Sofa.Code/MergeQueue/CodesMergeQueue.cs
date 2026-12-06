using Microsoft.EntityFrameworkCore;
using Sofa.Code.Bindings;
using Sofa.Code.Data;
using Sofa.Code.GitHub;
using Sofa.Code.Publishes;
using Sofa.Code.PullRequests;
using Sofa.Code.Pushes;
using Sofa.Contracts.Code;
using Wolverine;

namespace Sofa.Code.MergeQueue;

public sealed class CodesMergeQueue(CodeDb db, TimeProvider time, ILogger logger)
{
    public async Task<OutgoingMessages> MergeNextAsync(MergeNextInto merging, CancellationToken cancellation)
    {
        var ofTheBranch = await db.MergeQueue
            .Where(q => q.Repository == merging.Repository && q.IntoBranch == merging.IntoBranch)
            .ToListAsync(cancellation);
        if (MergeQueueRules.NextToMerge(ofTheBranch) is not { } next)
        {
            logger.LogInformation("Code merges nothing next into {Branch} of {Repository}: {Merging} merging, {Waiting} waiting",
                merging.IntoBranch, merging.Repository, ofTheBranch.Count(q => q.MergingSince is not null), ofTheBranch.Count(q => q.MergingSince is null));
            return [];
        }

        next.MergingSince = time.GetUtcNow();
        var kept = await db.PullRequests.SingleOrDefaultAsync(
            p => p.ProjectId == next.ProjectId && p.Repository == next.Repository && p.Number == next.Number, cancellation);
        return kept is null ? [new AskGitHubToMerge(next.Id)] : [new AskGitHubToMerge(next.Id), new MergeStarted(kept.AsRead)];
    }

    public async Task<OutgoingMessages> ConcludeAsync(
        QueuedMerge queued, MergeOutcome outcome, PullRequestOnGitHub? read, string why, string? mergeCommit, CancellationToken cancellation,
        string? head = null)
    {
        var outgoing = new OutgoingMessages();
        var wasMerging = queued.MergingSince is not null;
        db.MergeQueue.Remove(queued);
        if (outcome == MergeOutcome.Merged && mergeCommit is not null && wasMerging)
        {
            db.PushesByCode.Add(PushByCode.Leaving(queued.Repository, PushRules.Branches + queued.IntoBranch, mergeCommit, CodesPush.Merge, time.GetUtcNow()));
        }

        if (queued.PublishId is { } publishId)
        {
            outgoing.AddRange(await new CodesPublishes(db, time, logger).ConcludeAsync(publishId, outcome, why, mergeCommit, cancellation));
        }

        var kept = queued.PublishId is not null ? null : await db.PullRequests.SingleOrDefaultAsync(
            p => p.ProjectId == queued.ProjectId && p.Repository == queued.Repository && p.Number == queued.Number, cancellation);
        if (outcome == MergeOutcome.Merged && read is not null && kept is not null
            && await db.Bindings.FindAsync([queued.ProjectId], cancellation) is { } binding
            && await PullRequestTracking.SeeAsync(db, binding, queued.Repository, queued.Number,
                PullRequestRules.Seen(read, time.GetUtcNow()), cancellation) is { } merged)
        {
            outgoing.Add((object)merged);
        }

        if (MergeQueueRules.RefusalOf(outcome) is { } refusal && kept is not null)
        {
            outgoing.Add(new MergeAnswer(kept.AsRead, refusal, why, head ?? read?.Head?.Sha));
        }

        logger.LogInformation("Code's merge of {Key}'s pull request {Repository}#{Number} into {Branch}: {Outcome}{Why}",
            queued.WorkItemKey, queued.Repository, queued.Number, queued.IntoBranch, outcome, outcome == MergeOutcome.Merged ? "" : $", {why}");
        if (wasMerging)
        {
            outgoing.Add(new MergeNextInto(queued.Repository, queued.IntoBranch));
        }

        return outgoing;
    }

    public async Task<OutgoingMessages> HearAsync(PullRequestChanged changed, CancellationToken cancellation)
    {
        var outgoing = new OutgoingMessages();
        foreach (var queued in await db.MergeQueue.Where(q => q.Repository == changed.Repository && q.Number == changed.Number).ToListAsync(cancellation))
        {
            if (MergeQueueRules.WhatAChangeConcludes(queued, changed) is { } concluded)
            {
                outgoing.AddRange(await ConcludeAsync(queued, concluded.Outcome, null, concluded.Why, concluded.MergeCommit, cancellation, concluded.Head));
            }
        }

        return outgoing;
    }

    public async Task<OutgoingMessages> JudgeAsync(
        Pushed pushed, string? appBot, Guid workspaceId, Guid connectionId, int asked, CancellationToken cancellation)
    {
        if (!PushRules.IsByTheApp(pushed, appBot))
        {
            return [];
        }

        var mergingBeforeReadingCodesOwnPushes =
            await db.MergeQueue.Where(q => q.Repository == pushed.Repository && q.MergingSince != null).ToListAsync(cancellation);
        var makingBeforeReadingCodesOwnPushes =
            await db.IntegrationBranchesUnderMerge.Where(m => m.Repository == pushed.Repository).ToListAsync(cancellation);
        var madeByCode = (await db.PushesByCode.Where(u => u.Ref == pushed.Ref).ToListAsync(cancellation))
            .FirstOrDefault(made => PushRules.IsMadeByCode(made, pushed));
        if (madeByCode is not null)
        {
            db.PushesByCode.Remove(madeByCode);
            logger.LogInformation("The push to {Ref} in {Repository} is Code's own: {Why}", pushed.Ref, pushed.Repository, madeByCode.Why);
            return [];
        }

        if ((PushRules.AwaitsAMergeInto(pushed, mergingBeforeReadingCodesOwnPushes) || PushRules.AwaitsCodesMergesInto(pushed, makingBeforeReadingCodesOwnPushes))
            && asked < PushRules.MostTimesAPushAwaitsAMerge)
        {
            logger.LogInformation("The push to {Ref} in {Repository} waits for Code's merge into it to conclude", pushed.Ref, pushed.Repository);
            return [new JudgeThePushAgain(workspaceId, connectionId, pushed, asked + 1).DelayedFor(PushRules.APushAwaitsAMergeFor)];
        }

        var bindings = await KeptBindings.HoldingAsync(db, workspaceId, connectionId, pushed.Repository, cancellation);
        if (bindings.Count == 0)
        {
            return [];
        }

        var now = time.GetUtcNow();
        var grants = await db.Grants.Where(g => g.WorkspaceId == workspaceId && g.RunEndedAt == null && g.ExpiresAt > now).ToListAsync(cancellation);
        var verdict = PushRules.Judge(pushed, grants, now);
        if (verdict.Allowed)
        {
            return [];
        }

        var undoing = PushByCode.Leaving(pushed.Repository, pushed.Ref, PushRules.PutBackTo(pushed), CodesPush.Undoing, now);
        db.PushesByCode.Add(undoing);
        var project = grants.FirstOrDefault(g => verdict.RunsThatCouldHavePushed.Contains(g.RunId))?.ProjectId ?? bindings[0].ProjectId;
        return [new PutThePushBack(workspaceId, project, connectionId, pushed, undoing.Id, verdict.RunsThatCouldHavePushed, verdict.Why!)];
    }
}
