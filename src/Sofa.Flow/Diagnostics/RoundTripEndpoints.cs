using Sofa.Contracts.Execution;
using Sofa.Flow.Data;
using Wolverine.EntityFrameworkCore;

namespace Sofa.Flow.Diagnostics;

public static class RoundTripEndpoints
{
    public static IEndpointRouteBuilder MapRoundTrips(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/diagnostics/round-trips");

        group.MapPost("/", async (RoundTrips roundTrips, IDbContextOutbox<FlowDb> outbox, CancellationToken cancellation) =>
        {
            var trip = roundTrips.Start();
            await outbox.SendAsync(new Ping(trip.Id));
            await outbox.SaveChangesAndFlushMessagesAsync(cancellation);
            return Results.Accepted($"/diagnostics/round-trips/{trip.Id}", trip);
        });

        group.MapGet("/{id:guid}", (Guid id, RoundTrips roundTrips) =>
            roundTrips.Find(id) is { } trip ? Results.Ok(trip) : Results.NotFound());

        return endpoints;
    }
}
