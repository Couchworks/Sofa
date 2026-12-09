using Sofa.AppGateway.Access;

namespace Sofa.AppGateway.Execution;

public static class LevelMappingEndpoints
{
    public static RouteGroupBuilder MapLevelMapping(this RouteGroupBuilder workspace)
    {
        workspace.MapGet("/level-mapping", (SignedInWorkspaceUser user, ExecutionClient execution, CancellationToken cancellation) =>
                execution.MappingOf(user.WorkspaceId, cancellation))
            .WithName("GetLevelMapping")
            .WithSummary("The model and reasoning effort each Level maps to for each vendor in the Workspace, Sofa's defaults until an Admin changes one.");
        return workspace;
    }
}
