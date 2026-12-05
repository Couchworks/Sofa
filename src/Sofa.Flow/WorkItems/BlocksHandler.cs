using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Flow;
using Sofa.Flow.Data;
using Wolverine;

namespace Sofa.Flow.WorkItems;

public static class BlocksHandler
{
    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(
        AddABlock command, FlowDb db, WorkItemMoves moves, ILogger<AddABlock> logger, CancellationToken cancellation)
    {
        var (answer, outgoing) = await DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey, command.BlockingKey, moves,
            async (root, blocking) => root.Blocks.Add(blocking, await db.WorkItems.AsNoTracking()
                .Where(w => w.ProjectId == root.ProjectId && w.ParentId == null && w.FollowsUp == null)
                .ToListAsync(cancellation)), cancellation);
        if (answer.Refusal is null)
        {
            logger.LogInformation("User {UserId} made {Key} Blocked by {Blocking}", command.ByUserId, command.WorkItemKey, command.BlockingKey);
        }

        return (answer, outgoing);
    }

    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(
        RemoveABlock command, WorkItemMoves moves, ILogger<RemoveABlock> logger, CancellationToken cancellation)
    {
        var (answer, outgoing) = await DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey, command.BlockingKey, moves,
            (root, blocking) => Task.FromResult(root.Blocks.Remove(blocking)), cancellation);
        if (answer.Refusal is null)
        {
            logger.LogInformation("User {UserId} removed {Blocking}'s Block on {Key}", command.ByUserId, command.BlockingKey, command.WorkItemKey);
        }

        return (answer, outgoing);
    }

    public static async Task<OutgoingMessages> Handle(BlockersToCheck check, WorkItemMoves moves, ILogger<BlockersToCheck> logger, CancellationToken cancellation)
    {
        if (await moves.FindAsync(check.WorkspaceId, check.WorkItemId, cancellation) is not { } root)
        {
            return [];
        }

        var blockers = (await moves.StackBelowAsync(root, cancellation)).Select(BlockingRequest.Of).ToList();
        var steps = root.Blocks.Hear(blockers, check.ABlockerMoved, await moves.FlowOfAsync(root.ProjectId, cancellation), moves.Now);
        if (steps.Count == 0)
        {
            return [];
        }

        logger.LogInformation("{Key} heard of the Requests blocking it, {Blockers}{Moved}", root.Key,
            string.Join(", ", blockers.Select(b => $"{b.Key} {b.State} in {b.Phase}")), check.ABlockerMoved ? ", one of whose branches moved" : "");
        return await moves.MessagesForAsync(root, steps, cancellation);
    }

    public static async Task<OutgoingMessages> Handle(BlockingRequestMoved moved, FlowDb db, CancellationToken cancellation)
    {
        var roots = await db.WorkItems.AsNoTracking()
            .Where(w => w.ProjectId == moved.ProjectId && w.ParentId == null && w.FollowsUp == null && w.State != WorkItemState.Done)
            .ToListAsync(cancellation);
        var mover = roots.SingleOrDefault(w => w.RequestId == moved.RequestId)
            ?? await db.WorkItems.AsNoTracking().SingleOrDefaultAsync(
                w => w.ProjectId == moved.ProjectId && w.ParentId == null && w.FollowsUp == null && w.RequestId == moved.RequestId, cancellation);
        if (mover is null)
        {
            return [];
        }

        return [.. RequestStacks.Above(mover, [.. roots.Append(mover).DistinctBy(w => w.Id)])
            .Where(w => w.State != WorkItemState.Done)
            .Select(w => new BlockersToCheck(moved.WorkspaceId, w.Id, moved.HeadMoved && w.BlockedByRequests.Contains(moved.RequestId)))];
    }

    private static async Task<(FlowAnswer, OutgoingMessages)> DecideAsync(
        Guid workspaceId,
        string projectKey,
        string workItemKey,
        string blockingKey,
        WorkItemMoves moves,
        Func<WorkItem, WorkItem, Task<UsersDecision>> decide,
        CancellationToken cancellation)
    {
        if (await moves.FindAsync(workspaceId, projectKey, workItemKey, cancellation) is not { } root)
        {
            return WorkItemMoves.NoSuchWorkItem;
        }

        if (await moves.FindAsync(workspaceId, projectKey, blockingKey, cancellation) is not { IsAChild: false, IsAFollowUp: false } blocking)
        {
            return (FlowAnswer.Refused(FlowRefusal.Invalid, $"Project {projectKey} has no Request {blockingKey.Trim().ToUpperInvariant()}."), []);
        }

        var decision = await decide(root, blocking);
        return decision.Refusal is { } refusal
            ? (FlowAnswer.Refused(FlowRefusal.Invalid, refusal), [])
            : (FlowAnswer.Done, await moves.MessagesForAsync(root, decision.Steps, cancellation));
    }
}
