using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using Wolverine;

namespace Sofa.Flow.WorkItems;

public static class IntegrationBranchHandler
{
    public static async Task<OutgoingMessages> Handle(
        IntegrationBranchAnswer made, WorkItemMoves moves, ILogger<IntegrationBranchAnswer> logger, CancellationToken cancellation)
    {
        var outgoing = new OutgoingMessages();
        var root = await moves.RootInProjectAsync(made.ProjectId, made.RootKey, cancellation);
        if (root is { WorkspaceId: var workspaceId, State: WorkItemState.AwaitsIntegrationBranch } && workspaceId == made.WorkspaceId
            && made.Branch == IntegrationBranches.Of(root.Key))
        {
            var steps = root.Blocks.HearItsBranchMade(made.Conflicting ?? [], await moves.FlowOfAsync(root.ProjectId, cancellation), moves.Now);
            logger.LogInformation("{Key}'s Integration branch {Branch} is made from the Requests blocking it{Conflicting}", made.RootKey, made.Branch,
                made.Conflicting is { Count: > 0 } conflicting ? $", {string.Join(", ", conflicting)} conflicting" : "");
            return await moves.MessagesForAsync(root, steps, cancellation);
        }

        if (root is null || root.WorkspaceId != made.WorkspaceId || root.IntegrationBranch != made.Branch)
        {
            logger.LogWarning("Flow has no root {Key} whose Integration branch is {Branch}", made.RootKey, made.Branch);
            return outgoing;
        }

        var children = await moves.ChildrenToMoveAsync(root, cancellation);
        var flow = await moves.FlowOfAsync(root.ProjectId, cancellation);
        foreach (var child in children)
        {
            outgoing.AddRange(await moves.MessagesForAsync(child, child.Begin(flow, moves.Now), cancellation));
        }

        logger.LogInformation("{Key}'s Integration branch {Branch} is made, so its children begin", made.RootKey, made.Branch);
        return outgoing;
    }
}
