using Microsoft.EntityFrameworkCore;
using Sofa.Code.Data;
using Sofa.Code.GitHub;
using Sofa.Contracts.Code;
using Wolverine;

namespace Sofa.Code.PullRequests;

public sealed record CheckWhetherItMerges(Guid ProjectId, string Repository, long Number, int Asked);

public static class WhetherItMergesHandler
{
    public const string Queue = "whether-it-merges";

    public static object First(KeptPullRequest pull) =>
        new CheckWhetherItMerges(pull.ProjectId, pull.Repository, pull.Number, 1).DelayedFor(PullRequestRules.AsksWhetherItMergesEvery);

    public static async Task<OutgoingMessages> Handle(
        CheckWhetherItMerges check,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        ILogger<CheckWhetherItMerges> logger,
        CancellationToken cancellation)
    {
        var kept = await db.PullRequests.SingleOrDefaultAsync(
            p => p.ProjectId == check.ProjectId && p.Repository == check.Repository && p.Number == check.Number, cancellation);
        if (kept is not { State: PullRequestState.Open })
        {
            return [];
        }

        var token = await connections.ToReadPullRequestsOfAsync(kept.ConnectionId, kept.Repository, cancellation);
        var read = await gitHub.PullRequestAsync(token, kept.Repository, kept.Number, cancellation);
        if (read is { Mergeable: null, State: "open" })
        {
            if (!PullRequestRules.AsksAgain(check.Asked))
            {
                logger.LogWarning("GitHub didn't say whether {Repository}#{Number} merges after {Asked} asks", kept.Repository, kept.Number, check.Asked);
                return [];
            }

            var askedAgain = check with { Asked = check.Asked + 1 };
            return [askedAgain.DelayedFor(PullRequestRules.AsksWhetherItMergesEvery)];
        }

        if (read is null || PullRequestRules.EventForMerging(kept, read.Mergeable) is not { } change)
        {
            await db.SaveChangesAsync(cancellation);
            return [];
        }

        if (change is PullRequestConflicting
            && await db.MergeQueue.SingleOrDefaultAsync(q => q.ProjectId == kept.ProjectId && q.Repository == kept.Repository
                && q.Number == kept.Number && q.MergingSince == null, cancellation) is { } waitingToMerge)
        {
            db.MergeQueue.Remove(waitingToMerge);
        }

        await db.SaveChangesAsync(cancellation);
        logger.LogInformation("Code sent {Event} for {WorkItemKey}: pull request {Repository}#{Number}",
            change.GetType().Name, kept.WorkItemKey, kept.Repository, kept.Number);
        return [change];
    }
}
