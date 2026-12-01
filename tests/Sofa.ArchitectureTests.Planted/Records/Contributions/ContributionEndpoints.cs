using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Sofa.Records.Contributions;

public static class ContributionEndpoints
{
    public static IEndpointRouteBuilder MapContributions(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/workspaces/{workspaceId:guid}/runs/{runId:guid}/contribution", Keep);
        endpoints.MapGet("/workspaces/{workspaceId:guid}/runs/{runId:guid}/contribution", Keep);
        return endpoints;
    }

    private static string Keep(Guid workspaceId, Guid runId) => $"{workspaceId}/{runId}";
}
