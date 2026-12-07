using Microsoft.AspNetCore.Http.HttpResults;
using Sofa.AppGateway.Access;
using Sofa.AppGateway.Flow;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Notices;

namespace Sofa.AppGateway.Notices;

public static class PreviewOpeningEndpoints
{
    public static RouteGroupBuilder MapPreviewOpenings(this RouteGroupBuilder workspace)
    {
        workspace.MapPost("/projects/{key}/work-items/{workItemKey}/preview/openings", OpenThePreview)
            .WithName("OpenThePreview")
            .WithSummary("Counts the Work Item's Preview as opened, against its Project, and answers where it is: the Preview of its head, or the one a guide of it was shown in.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return workspace;
    }

    private static async Task<Results<Ok<OpenedPreview>, ProblemHttpResult>> OpenThePreview(
        string key,
        string workItemKey,
        PreviewToOpen opening,
        SignedInWorkspaceUser user,
        FlowClient flow,
        PreviewOpeningCounts counts,
        TimeProvider time,
        CancellationToken cancellation)
    {
        if (await flow.WorkItemAsync(user.WorkspaceId, key, workItemKey, cancellation) is not { } workItem)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such Work Item.");
        }

        if (AddressOf(workItem, opening.GuideRunId) is not { } address)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Work Item has no Preview to open.");
        }

        await counts.CountAsync(new CountPreviewOpened(Guid.CreateVersion7(), user.WorkspaceId, workItem.ProjectId, workItem.Id, time.GetUtcNow()));
        return TypedResults.Ok(new OpenedPreview(address));
    }

    private static string? AddressOf(WorkItemDetails workItem, Guid? guideRunId) =>
        guideRunId is { } runId
            ? new[] { workItem.Guide }.Concat(workItem.EarlierGuides ?? []).SingleOrDefault(guide => guide?.RunId == runId)?.PreviewAddress
            : workItem.Preview is { State: PreviewState.Ready } preview ? preview.Address : null;
}
