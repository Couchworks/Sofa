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

    private static async Task<OutgoingMessages> HearAsync(
        Guid workspaceId, Guid projectId, string projectKey, string workItemKey, WorkItemPreview preview, WorkItemMoves moves, ILogger logger,
        CancellationToken cancellation)
    {
        if (await moves.FindAsync(workspaceId, projectKey, workItemKey, cancellation) is not { } workItem || workItem.ProjectId != projectId)
        {
            logger.LogInformation("Flow has no Work Item {Key} for the Preview of {Commit}", workItemKey, preview.Commit);
            return [];
        }

        if (!workItem.HearPreview(preview))
        {
            return [];
        }

        logger.LogInformation("Flow heard {Key}'s Preview of {Commit} is {State}: {Address}{Description}",
            workItem.Key, preview.Commit, preview.State, preview.Address, preview.Description);
        return await moves.MessagesForAsync(workItem, [], cancellation);
    }
}
