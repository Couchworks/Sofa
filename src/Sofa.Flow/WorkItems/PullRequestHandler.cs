using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using Sofa.Flow.Data;
using Wolverine;

namespace Sofa.Flow.WorkItems;

public static class PullRequestHandler
{
    public static Task<OutgoingMessages> Handle(PullRequestOpened opened, FlowDb db, WorkItemMoves moves, ILogger<PullRequestOpened> logger, CancellationToken cancellation) =>
        HearAsync(opened, db, moves, logger, cancellation);

    public static Task<OutgoingMessages> Handle(PullRequestMerged merged, FlowDb db, WorkItemMoves moves, ILogger<PullRequestMerged> logger, CancellationToken cancellation) =>
        HearAsync(merged, db, moves, logger, cancellation);

    public static Task<OutgoingMessages> Handle(
        PullRequestClosedUnmerged closed, FlowDb db, WorkItemMoves moves, ILogger<PullRequestClosedUnmerged> logger, CancellationToken cancellation) =>
        HearAsync(closed, db, moves, logger, cancellation);

    public static Task<OutgoingMessages> Handle(
        PullRequestConflicting conflicting, FlowDb db, WorkItemMoves moves, ILogger<PullRequestConflicting> logger, CancellationToken cancellation) =>
        HearWhetherItMergesAsync(conflicting, merges: false, db, moves, logger, cancellation);

    public static Task<OutgoingMessages> Handle(
        PullRequestMergeable mergeable, FlowDb db, WorkItemMoves moves, ILogger<PullRequestMergeable> logger, CancellationToken cancellation) =>
        HearWhetherItMergesAsync(mergeable, merges: true, db, moves, logger, cancellation);

    public static async Task<OutgoingMessages> Handle(
        PullRequestMergeRefused refused, FlowDb db, WorkItemMoves moves, ILogger<PullRequestMergeRefused> logger, CancellationToken cancellation)
    {
        var pull = refused.PullRequest;
        if (await moves.FindAsync(pull.WorkspaceId, pull.ProjectKey, pull.WorkItemKey, cancellation) is not { } workItem
            || workItem.ProjectId != pull.ProjectId)
        {
            return [];
        }

        var steps = workItem.HearMergeRefused(refused.Refusal, refused.Why, await moves.FlowOfAsync(workItem.ProjectId, cancellation), moves.Now);
        var outgoing = await moves.MessagesForAsync(workItem, steps, cancellation);
        await db.SaveChangesAsync(cancellation);
        logger.LogInformation("Flow heard Sofa couldn't merge {Key}'s pull request {Repository}#{Number}: {Refusal}, {Why}",
            workItem.Key, pull.Repository, pull.Number, refused.Refusal, refused.Why);
        return outgoing;
    }

    private static async Task<OutgoingMessages> HearWhetherItMergesAsync(
        IPullRequestEvent heard, bool merges, FlowDb db, WorkItemMoves moves, ILogger logger, CancellationToken cancellation)
    {
        var pull = heard.PullRequest;
        if (await moves.FindAsync(pull.WorkspaceId, pull.ProjectKey, pull.WorkItemKey, cancellation) is not { } workItem
            || workItem.ProjectId != pull.ProjectId)
        {
            return [];
        }

        var steps = workItem.HearWhetherItMerges(PullRequestOf(pull), merges, moves.Now, await moves.FlowOfAsync(workItem.ProjectId, cancellation));
        var outgoing = await moves.MessagesForAsync(workItem, steps, cancellation);
        await db.SaveChangesAsync(cancellation);
        logger.LogInformation("Flow heard {Key}'s pull request {Repository}#{Number} {Merges}", workItem.Key, pull.Repository, pull.Number,
            merges ? "merges again" : $"conflicts with {pull.BaseBranch}");
        return outgoing;
    }

    private static WorkItemPullRequest PullRequestOf(PullRequestOfWorkItem pull) =>
        new(pull.Repository, pull.Number, pull.Url, pull.State, pull.IntoDefaultBranch, pull.BaseBranch);

    private static async Task<OutgoingMessages> HearAsync(
        IPullRequestEvent heard, FlowDb db, WorkItemMoves moves, ILogger logger, CancellationToken cancellation)
    {
        var pull = heard.PullRequest;
        if (await moves.FindAsync(pull.WorkspaceId, pull.ProjectKey, pull.WorkItemKey, cancellation) is not { } workItem
            || workItem.ProjectId != pull.ProjectId)
        {
            logger.LogInformation("Flow has no Work Item {Key} for pull request {Repository}#{Number}", pull.WorkItemKey, pull.Repository, pull.Number);
            return [];
        }

        var steps = workItem.HearPullRequest(PullRequestOf(pull), moves.Now);
        var outgoing = await moves.MessagesForAsync(workItem, steps, cancellation);
        await db.SaveChangesAsync(cancellation);
        logger.LogInformation("Flow heard {Key}'s pull request {Repository}#{Number} is {State}", workItem.Key, pull.Repository, pull.Number, pull.State);
        return outgoing;
    }
}
