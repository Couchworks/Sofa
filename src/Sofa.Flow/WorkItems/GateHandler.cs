using Sofa.Contracts.Flow;
using Wolverine;

namespace Sofa.Flow.WorkItems;

public static class GateHandler
{
    public static Task<(FlowAnswer, OutgoingMessages)> Handle(ApprovePhase command, WorkItemMoves moves, CancellationToken cancellation) =>
        moves.DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey,
            (workItem, flow) => workItem.Approve(command.Phase, command.ByUserId, moves.Now, flow, command.HeldBack), cancellation);

    public static Task<(FlowAnswer, OutgoingMessages)> Handle(SendPhaseBack command, WorkItemMoves moves, CancellationToken cancellation) =>
        moves.DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey,
            (workItem, flow) => WorkItemRules.CommentProblem(command.Comment) is { } problem
                ? UsersDecision.Refused(problem)
                : workItem.SendBack(command.Phase, command.ByUserId, command.Comment, flow, moves.Now),
            cancellation);

    public static Task<(FlowAnswer, OutgoingMessages)> Handle(ResolveConflict command, WorkItemMoves moves, CancellationToken cancellation) =>
        moves.DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey,
            (workItem, flow) => workItem.Merge.Resolve(command.ByUserId, flow, moves.Now), cancellation);

    public static Task<(FlowAnswer, OutgoingMessages)> Handle(GrantOneMoreFixRound command, WorkItemMoves moves, CancellationToken cancellation) =>
        moves.DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey,
            (workItem, flow) => workItem.Review.GrantOneMoreFixRound(command.ByUserId, flow, moves.Now), cancellation);

    public static Task<(FlowAnswer, OutgoingMessages)> Handle(LeaveFixesAsIs command, WorkItemMoves moves, CancellationToken cancellation) =>
        moves.DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey,
            (workItem, flow) => workItem.Review.LeaveFixesAsIs(command.ByUserId, flow, moves.Now), cancellation);

    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(
        GoOnWithoutRun command, WorkItemMoves moves, ILogger<GoOnWithoutRun> logger, CancellationToken cancellation)
    {
        var taken = await moves.DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey,
            (workItem, flow) => workItem.GoOnWithout(command.RunId, flow, moves.Now), cancellation);
        if (taken.Item1.Refusal is null)
        {
            logger.LogInformation("{Key} goes on without Run {RunId}, as User {UserId} decided", command.WorkItemKey, command.RunId, command.ByUserId);
        }

        return taken;
    }
}
