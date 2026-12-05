using Microsoft.Extensions.Options;
using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using Wolverine;

namespace Sofa.Flow.WorkItems;

public static class PreviewHandler
{
    public static Task<OutgoingMessages> Handle(PreviewReady ready, WorkItemMoves moves, ILogger<PreviewReady> logger, CancellationToken cancellation) =>
        HearAsync(ready.WorkspaceId, ready.ProjectId, ready.ProjectKey, ready.WorkItemKey,
            new WorkItemPreview(PreviewState.Ready, ready.Commit, ready.Address, null, null), moves, logger, cancellation);

    public static Task<OutgoingMessages> Handle(PreviewFailed failed, WorkItemMoves moves, ILogger<PreviewFailed> logger, CancellationToken cancellation) =>
        HearAsync(failed.WorkspaceId, failed.ProjectId, failed.ProjectKey, failed.WorkItemKey,
            new WorkItemPreview(PreviewState.Failed, failed.Commit, null, failed.Description, failed.LogUrl), moves, logger, cancellation);

    public static async Task<OutgoingMessages> Handle(
        PullRequestHeadSeen moved, WorkItemMoves moves, ILogger<PullRequestHeadSeen> logger, CancellationToken cancellation)
    {
        if (await moves.FindAsync(moved.WorkspaceId, moved.ProjectKey, moved.WorkItemKey, cancellation) is not { } workItem || workItem.ProjectId != moved.ProjectId)
        {
            return [];
        }

        var headBefore = workItem.Head;
        var steps = workItem.Showcase.HearHead(moved.Commit, await moves.FlowOfAsync(workItem.ProjectId, cancellation), moves.Now);
        logger.LogInformation("Flow heard the head of {Key}'s pull request: {Commit}", workItem.Key, moved.Commit);
        var outgoing = await moves.MessagesForAsync(workItem, steps, cancellation);
        if (!workItem.IsAChild && headBefore is not null && workItem.Head != headBefore)
        {
            outgoing.Add(new BlockingRequestMoved(workItem.WorkspaceId, workItem.ProjectId, workItem.RequestId, HeadMoved: true));
        }

        return outgoing;
    }

    public static async Task<OutgoingMessages> Handle(
        PreviewWaitRanOut ranOut, WorkItemMoves moves, IOptions<PreviewOptions> previews, ILogger<PreviewWaitRanOut> logger, CancellationToken cancellation)
    {
        if (await moves.FindAsync(ranOut.WorkspaceId, ranOut.WorkItemId, cancellation) is not { } workItem)
        {
            return [];
        }

        var steps = workItem.Showcase.HearTheWaitRanOut(ranOut.Since, previews.Value.WaitAtMost, moves.Now);
        if (steps.Count == 0)
        {
            return [];
        }

        logger.LogInformation("{Key} waited for its Preview since {Since} and none came", workItem.Key, ranOut.Since);
        return await moves.MessagesForAsync(workItem, steps, cancellation);
    }

    public static Task<(FlowAnswer, OutgoingMessages)> Handle(RetryThePreview command, WorkItemMoves moves, CancellationToken cancellation) =>
        moves.DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey,
            (workItem, flow) => workItem.Showcase.Retry(flow, moves.Now), cancellation);

    public static Task<(FlowAnswer, OutgoingMessages)> Handle(GoOnWithoutAPreview command, WorkItemMoves moves, CancellationToken cancellation) =>
        moves.DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey,
            (workItem, flow) => workItem.Showcase.GoOnWithout(flow, moves.Now), cancellation);

    private static async Task<OutgoingMessages> HearAsync(
        Guid workspaceId, Guid projectId, string projectKey, string workItemKey, WorkItemPreview preview, WorkItemMoves moves, ILogger logger,
        CancellationToken cancellation)
    {
        if (await moves.FindAsync(workspaceId, projectKey, workItemKey, cancellation) is not { } workItem || workItem.ProjectId != projectId)
        {
            logger.LogInformation("Flow has no Work Item {Key} for the Preview of {Commit}", workItemKey, preview.Commit);
            return [];
        }

        var before = workItem.Preview;
        var steps = workItem.Showcase.HearPreview(preview, await moves.FlowOfAsync(workItem.ProjectId, cancellation), moves.Now);
        if (workItem.Preview == before)
        {
            return [];
        }

        logger.LogInformation("Flow heard {Key}'s Preview of {Commit} is {State}: {Address}{Description}",
            workItem.Key, preview.Commit, preview.State, preview.Address, preview.Description);
        return await moves.MessagesForAsync(workItem, steps, cancellation);
    }
}
