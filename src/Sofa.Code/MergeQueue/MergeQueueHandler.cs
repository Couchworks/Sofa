using Microsoft.EntityFrameworkCore;
using Sofa.Code.Data;
using Sofa.Code.GitHub;
using Sofa.Code.PullRequests;
using Sofa.Code.Pushes;
using Sofa.Contracts.Code;
using Wolverine;

namespace Sofa.Code.MergeQueue;

public sealed record CheckTheMerge(Guid QueuedId, int Checks);

public static class MergeQueueHandler
{
    public const string Queue = "merge-queue";

    public static async Task<OutgoingMessages> Handle(
        QueueForMerge queueing,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        TimeProvider time,
        ILogger<QueueForMerge> logger,
        CancellationToken cancellation)
    {
        var kept = await db.PullRequests.SingleOrDefaultAsync(
            p => p.ProjectId == queueing.ProjectId && p.Repository == queueing.Repository && p.Number == queueing.Number, cancellation);
        if (kept is null)
        {
            logger.LogWarning("Code knows no pull request {Repository}#{Number} of {Key} to queue", queueing.Repository, queueing.Number, queueing.WorkItemKey);
            return [];
        }

        var token = await connections.ToReadPullRequestsOfAsync(kept.ConnectionId, kept.Repository, cancellation);
        var read = await gitHub.PullRequestAsync(token, kept.Repository, kept.Number, cancellation);
        var problem = read is null ? "GitHub no longer has it." : MergeQueueRules.ProblemQueueing(queueing.IntoBranch, read);
        if (read is null || problem is not null)
        {
            return [new PullRequestMergeRefused(kept.AsRead, MergeRefusal.NotMerged, problem!)];
        }

        var before = await db.MergeQueue.SingleOrDefaultAsync(
            q => q.ProjectId == kept.ProjectId && q.Repository == kept.Repository && q.Number == kept.Number, cancellation);
        if (before is { MergingSince: not null })
        {
            return [];
        }

        if (before is not null)
        {
            db.MergeQueue.Remove(before);
        }

        db.MergeQueue.Add(new QueuedMerge
        {
            Id = Guid.CreateVersion7(),
            WorkspaceId = kept.WorkspaceId,
            ProjectId = kept.ProjectId,
            ConnectionId = kept.ConnectionId,
            Repository = kept.Repository,
            Number = kept.Number,
            WorkItemKey = kept.WorkItemKey,
            IntoBranch = queueing.IntoBranch,
            ExpectedHead = read.Head?.Sha ?? kept.HeadSha,
            QueuedAt = time.GetUtcNow(),
        });
        await db.SaveChangesAsync(cancellation);
        logger.LogInformation("Code queued {Key}'s pull request {Repository}#{Number} to merge into {Branch}",
            kept.WorkItemKey, kept.Repository, kept.Number, queueing.IntoBranch);
        return await MergeNextAsync(db, connections, gitHub, kept.Repository, queueing.IntoBranch, time, logger, cancellation);
    }

    public static async Task<OutgoingMessages> Handle(
        CheckTheMerge check,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        TimeProvider time,
        ILogger<CheckTheMerge> logger,
        CancellationToken cancellation)
    {
        if (await db.MergeQueue.FindAsync([check.QueuedId], cancellation) is not { MergingSince: not null } merging)
        {
            return [];
        }

        var token = await connections.ToReadPullRequestsOfAsync(merging.ConnectionId, merging.Repository, cancellation);
        var read = await gitHub.PullRequestAsync(token, merging.Repository, merging.Number, cancellation);
        var outcome = MergeQueueRules.OutcomeOf(merging, read, check.Checks);
        if (outcome == MergeOutcome.StillMerging)
        {
            return [new CheckTheMerge(merging.Id, check.Checks + 1).DelayedFor(MergeQueueRules.ChecksEvery)];
        }

        return await ConcludeAsync(merging, outcome, read, MergeQueueRules.WhyNotMerged(merging, read, null), read?.MergeCommitSha,
            db, connections, gitHub, time, logger, cancellation);
    }

    public static async Task<OutgoingMessages> MergeNextAsync(
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        string repository,
        string into,
        TimeProvider time,
        ILogger logger,
        CancellationToken cancellation)
    {
        var ofTheBranch = await db.MergeQueue.Where(q => q.Repository == repository && q.IntoBranch == into).ToListAsync(cancellation);
        if (MergeQueueRules.NextToMerge(ofTheBranch) is not { } next)
        {
            return [];
        }

        next.MergingSince = time.GetUtcNow();
        try
        {
            await db.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateException)
        {
            logger.LogInformation("Another merge into {Branch} of {Repository} started first", into, repository);
            return [];
        }

        var token = await connections.ToChangeRefsOfAsync(next.ConnectionId, next.Repository, cancellation);
        var asked = await gitHub.MergeAsync(token, next.Repository, next.Number, next.ExpectedHead, cancellation);
        logger.LogInformation("Code asked GitHub to merge {Key}'s pull request {Repository}#{Number} into {Branch} at {Head}: {Answer}",
            next.WorkItemKey, next.Repository, next.Number, into, next.ExpectedHead, asked.Refusal ?? (asked.AlreadyMerged ? "already merged" : "accepted"));
        if (asked.Accepted)
        {
            return [new CheckTheMerge(next.Id, 1).DelayedFor(MergeQueueRules.ChecksEvery)];
        }

        var read = await gitHub.PullRequestAsync(
            await connections.ToReadPullRequestsOfAsync(next.ConnectionId, next.Repository, cancellation), next.Repository, next.Number, cancellation);
        var outcome = MergeQueueRules.OutcomeOf(next, read, MergeQueueRules.MostChecks);
        return await ConcludeAsync(next, outcome, read, MergeQueueRules.WhyNotMerged(next, read, asked.Refusal), read?.MergeCommitSha,
            db, connections, gitHub, time, logger, cancellation);
    }

    public static async Task<OutgoingMessages> ConcludeAsync(
        QueuedMerge queued,
        MergeOutcome outcome,
        PullRequestOnGitHub? read,
        string why,
        string? mergeCommit,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        TimeProvider time,
        ILogger logger,
        CancellationToken cancellation)
    {
        var outgoing = new OutgoingMessages();
        var wasMerging = queued.MergingSince is not null;
        db.MergeQueue.Remove(queued);
        if (outcome == MergeOutcome.Merged && mergeCommit is not null && wasMerging)
        {
            db.PushesByCode.Add(PushByCode.Leaving(queued.Repository, PushRules.Branches + queued.IntoBranch, mergeCommit, CodesPush.Merge, time.GetUtcNow()));
        }

        var kept = await db.PullRequests.SingleOrDefaultAsync(
            p => p.ProjectId == queued.ProjectId && p.Repository == queued.Repository && p.Number == queued.Number, cancellation);
        if (outcome == MergeOutcome.Merged && read is not null && kept is not null
            && await db.Bindings.FindAsync([queued.ProjectId], cancellation) is { } binding
            && await PullRequestTracking.SeeAsync(db, binding, queued.Repository, queued.Number,
                PullRequestEndpoints.Seen(read, time.GetUtcNow()), cancellation) is { } merged)
        {
            outgoing.Add((object)merged);
        }

        if (outcome is not (MergeOutcome.Merged or MergeOutcome.StillMerging) && kept is not null)
        {
            outgoing.Add(new PullRequestMergeRefused(kept.AsRead, RefusalOf(outcome), why));
        }

        try
        {
            await db.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogInformation("{Key}'s merge was concluded already", queued.WorkItemKey);
            return [];
        }

        logger.LogInformation("Code's merge of {Key}'s pull request {Repository}#{Number} into {Branch}: {Outcome}{Why}",
            queued.WorkItemKey, queued.Repository, queued.Number, queued.IntoBranch, outcome, outcome == MergeOutcome.Merged ? "" : $", {why}");
        if (wasMerging)
        {
            outgoing.AddRange(await MergeNextAsync(db, connections, gitHub, queued.Repository, queued.IntoBranch, time, logger, cancellation));
        }

        return outgoing;
    }

    private static MergeRefusal RefusalOf(MergeOutcome outcome) => outcome switch
    {
        MergeOutcome.HeadMoved => MergeRefusal.HeadMoved,
        MergeOutcome.Conflicting => MergeRefusal.Conflicting,
        _ => MergeRefusal.NotMerged,
    };
}
