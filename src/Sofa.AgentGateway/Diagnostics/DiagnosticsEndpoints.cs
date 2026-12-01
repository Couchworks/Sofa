using System.Security.Claims;
using Sofa.AgentGateway.Runs;

namespace Sofa.AgentGateway.Diagnostics;

public static class DiagnosticsEndpoints
{
    public static IEndpointRouteBuilder MapDiagnostics(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/diagnostics/run", (ClaimsPrincipal run) => RunTokenHolder.Of(run))
            .RequireAuthorization(RunTokenPolicy.Name);
        return endpoints;
    }
}
