using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Sofa.Flow.Diagnostics;

public static class RoundTripEndpoints
{
    public static IEndpointRouteBuilder MapRoundTrips(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGroup("/diagnostics/round-trips").MapGet("/{id:guid}", (Guid id) => id);
}
