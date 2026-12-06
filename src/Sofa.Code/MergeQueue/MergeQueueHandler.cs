using Microsoft.EntityFrameworkCore;
using Sofa.Code.Data;
using Sofa.Code.GitHub;
using Sofa.Contracts.Code;
using Wolverine;

namespace Sofa.Code.MergeQueue;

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
            return [new MergeAnswer(kept.AsRead, MergeRefusal.NotMerged, problem!)];
        }

        if (MergeQueueRules.HeadMovedBeforeQueueing(queueing.ExpectedHead, read) is { } moved)
        {
            return [new MergeAnswer(kept.AsRead, MergeRefusal.HeadMoved, moved, read.Head?.Sha)];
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
            ExpectedHead = queueing.ExpectedHead ?? read.Head?.Sha ?? kept.HeadSha,
            QueuedAt = time.GetUtcNow(),
        });
        logger.LogInformation("Code queued {Key}'s pull request {Repository}#{Number} to merge into {Branch}",
            kept.WorkItemKey, kept.Repository, kept.Number, queueing.IntoBranch);
        return [new MergeNextInto(kept.Repository, queueing.IntoBranch)];
    }

    public static async Task Handle(TakeOffTheMergeQueue taking, CodeDb db, ILogger<TakeOffTheMergeQueue> logger, CancellationToken cancellation)
    {
        var queued = await db.MergeQueue.SingleOrDefaultAsync(
            q => q.ProjectId == taking.ProjectId && q.Repository == taking.Repository && q.Number == taking.Number, cancellation);
        if (queued is null || queued.MergingSince is not null)
        {
            logger.LogInformation("Code left {Key}'s pull request {Repository}#{Number} as it was: {Why}", taking.WorkItemKey, taking.Repository,
                taking.Number, queued is null ? "it isn't queued" : "its merge has started");
            return;
        }

        db.MergeQueue.Remove(queued);
        logger.LogInformation("Code took {Key}'s pull request {Repository}#{Number} off its merge queue", taking.WorkItemKey, taking.Repository, taking.Number);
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

        return await new CodesMergeQueue(db, time, logger).ConcludeAsync(
            merging, outcome, read, MergeQueueRules.WhyNotMerged(merging, read, null), read?.MergeCommitSha, cancellation);
    }

    public static Task<OutgoingMessages> Handle(
        MergeNextInto merging, CodeDb db, TimeProvider time, ILogger<MergeNextInto> logger, CancellationToken cancellation) =>
        new CodesMergeQueue(db, time, logger).MergeNextAsync(merging, cancellation);

    public static async Task<OutgoingMessages> Handle(
        AskGitHubToMerge asking,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        TimeProvider time,
        ILogger<AskGitHubToMerge> logger,
        CancellationToken cancellation)
    {
        if (await db.MergeQueue.FindAsync([asking.QueuedId], cancellation) is not { MergingSince: not null } next)
        {
            return [];
        }

        var token = await connections.ToChangeRefsOfAsync(next.ConnectionId, next.Repository, cancellation);
        if (next.MainBranchAt is not null
            && MergeQueueRules.MainBranchMovedSince(next, await gitHub.HeadOfBranchAsync(token, next.Repository, next.IntoBranch, cancellation)) is { } moved)
        {
            return await new CodesMergeQueue(db, time, logger).ConcludeAsync(next, MergeOutcome.MainBranchMoved, null, moved, null, cancellation);
        }

        var asked = await gitHub.MergeAsync(token, next.Repository, next.Number, next.ExpectedHead, cancellation);
        logger.LogInformation("Code asked GitHub to merge {Key}'s pull request {Repository}#{Number} into {Branch} at {Head}: {Answer}",
            next.WorkItemKey, next.Repository, next.Number, next.IntoBranch, next.ExpectedHead, asked.Refusal ?? (asked.AlreadyMerged ? "already merged" : "accepted"));
        if (asked.Accepted)
        {
            return [new CheckTheMerge(next.Id, 1).DelayedFor(MergeQueueRules.ChecksEvery)];
        }

        var read = await gitHub.PullRequestAsync(
            await connections.ToReadPullRequestsOfAsync(next.ConnectionId, next.Repository, cancellation), next.Repository, next.Number, cancellation);
        var outcome = MergeQueueRules.OutcomeOf(next, read, MergeQueueRules.MostChecks);
        return await new CodesMergeQueue(db, time, logger).ConcludeAsync(
            next, outcome, read, MergeQueueRules.WhyNotMerged(next, read, asked.Refusal), read?.MergeCommitSha, cancellation);
    }
}
