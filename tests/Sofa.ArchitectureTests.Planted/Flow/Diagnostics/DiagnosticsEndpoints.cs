using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Sofa.Flow.Diagnostics;

public static class DiagnosticsEndpoints
{
    public static IEndpointRouteBuilder MapDiagnostics(this IEndpointRouteBuilder endpoints)
    {
        var diagnostics = endpoints.MapGroup("/diagnostics");
        diagnostics.MapPost("/test-runs", (string task) => task);
        diagnostics.MapMethods("/pings", [HttpMethods.Get, HttpMethods.Post], () => "pong");
        return endpoints;
    }
}
