using Microsoft.AspNetCore.Http.HttpResults;
using Sofa.AppGateway.Access;
using Sofa.AppGateway.Flow;
using Sofa.Contracts.Execution;

namespace Sofa.AppGateway.Execution;

public static class WorkItemFiguresEndpoints
{
    public static RouteGroupBuilder MapWorkItemFigures(this RouteGroupBuilder workspace)
    {
        workspace.MapGet("/projects/{key}/work-items/{workItemKey}/figures", GetWorkItemFigures)
            .WithName("GetWorkItemFigures")
            .WithSummary("What the Work Item's ended Runs and its children's spent, added up from Claude Code's results as estimates, and how many kept no figures.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return workspace;
    }

    private static async Task<Results<Ok<WorkItemFigures>, ProblemHttpResult>> GetWorkItemFigures(
        string key, string workItemKey, SignedInWorkspaceUser user, FlowClient flow, ExecutionClient execution, CancellationToken cancellation) =>
        await flow.WorkItemAsync(user.WorkspaceId, key, workItemKey, cancellation) is { } workItem
            ? TypedResults.Ok(await execution.FiguresOf(
                user.WorkspaceId, [workItem.Id, .. (workItem.Children ?? []).Select(child => child.Id)], cancellation))
            : TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such Work Item.");
}
