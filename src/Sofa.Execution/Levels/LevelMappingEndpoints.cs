using Microsoft.EntityFrameworkCore;
using Sofa.Execution.Data;

namespace Sofa.Execution.Levels;

public static class LevelMappingEndpoints
{
    public static IEndpointRouteBuilder MapLevelMapping(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/workspaces/{workspaceId:guid}/level-mapping", async (Guid workspaceId, ExecutionDb db, CancellationToken cancellation) =>
            await db.MappingOfAsync(workspaceId, cancellation));
        return endpoints;
    }
}
