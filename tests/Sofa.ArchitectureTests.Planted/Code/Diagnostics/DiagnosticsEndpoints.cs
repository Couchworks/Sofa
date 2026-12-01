using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Sofa.Code.Diagnostics;

public static class DiagnosticsEndpoints
{
    public static IEndpointRouteBuilder MapDiagnostics(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/diagnostics/pushes", (string branch) => branch);
}
