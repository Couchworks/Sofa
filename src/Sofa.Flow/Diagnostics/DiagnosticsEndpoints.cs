using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Identity;
using Sofa.Flow.Data;
using Sofa.Flow.Projects;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace Sofa.Flow.Diagnostics;

public static class DiagnosticsEndpoints
{
    private const string DefaultTask = "Write a haiku about sofas.";

    private static readonly TimeSpan IdentityAnswersWithin = TimeSpan.FromSeconds(30);

    public static IEndpointRouteBuilder MapDiagnostics(this IEndpointRouteBuilder endpoints)
    {
        var diagnostics = endpoints.MapGroup("/diagnostics");
        diagnostics.MapPost("/round-trips", StartRoundTrip);
        diagnostics.MapGet("/round-trips/{id:guid}", (Guid id, RoundTrips roundTrips) =>
            roundTrips.Find(id) is { } trip ? Results.Ok(trip) : Results.NotFound());
        diagnostics.MapPost("/agents", RegisterAgent);
        diagnostics.MapPost("/test-runs", StartTestRun);
        return endpoints;
    }

    private static async Task<IResult> StartRoundTrip(RoundTrips roundTrips, IDbContextOutbox<FlowDb> outbox, CancellationToken cancellation)
    {
        var trip = roundTrips.Start();
        await outbox.SendAsync(new Ping(trip.Id));
        await outbox.SaveChangesAndFlushMessagesAsync(cancellation);
        return Results.Accepted($"/diagnostics/round-trips/{trip.Id}", trip);
    }

    private static async Task<IResult> RegisterAgent(AgentToRegister agent, IMessageBus bus, CancellationToken cancellation)
    {
        var command = new RegisterAgent(Guid.CreateVersion7(), agent.WorkspaceId, agent.Name, agent.Owner);
        var registration = await bus.InvokeAsync<AgentRegistrationAnswer>(command, cancellation, IdentityAnswersWithin);
        return registration.Registered
            ? Results.Created($"/diagnostics/agents/{registration.AgentId}", registration)
            : Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: registration.RefusedBecause);
    }

    private static async Task<IResult> StartTestRun(TestRunToStart toStart, IDbContextOutbox<FlowDb> outbox, CancellationToken cancellation)
    {
        var db = outbox.DbContext;
        var key = ProjectRules.NormalizeKey(toStart.ProjectKey);
        var project = await db.Projects.AsNoTracking()
            .SingleOrDefaultAsync(p => p.WorkspaceId == toStart.WorkspaceId && p.Key == key, cancellation);
        if (project is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such Project.");
        }

        var phase = await db.Phases.AsNoTracking()
            .SingleOrDefaultAsync(p => p.ProjectId == project.Id && p.Name == toStart.Phase, cancellation);
        if (phase is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: $"Project {key}'s Flow has no {toStart.Phase} Phase.");
        }

        var workItem = toStart.WorkItemKey is { } workItemKey
            ? await db.WorkItems.AsNoTracking()
                .SingleOrDefaultAsync(w => w.ProjectId == project.Id && w.Key == workItemKey.Trim().ToUpperInvariant(), cancellation)
            : null;
        if (toStart.WorkItemKey is not null && workItem is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: $"Project {key} has no Work Item {toStart.WorkItemKey}.");
        }

        var agent = await db.Agents.AsNoTracking().SingleAsync(a => a.ProjectId == project.Id && a.Id == phase.CastAgentId, cancellation);
        var run = new StartRun(
            Guid.CreateVersion7(),
            project.WorkspaceId,
            project.Id,
            WorkItemId: workItem?.Id ?? Guid.CreateVersion7(),
            phase.Name,
            agent.Id,
            agent.Level,
            agent.PinnedVendor,
            project.VendorOrder,
            phase.Sandbox,
            toStart.DelegatingUserId,
            toStart.Priority ?? Priority.None,
            TestBriefs.Of(agent, project.Key, phase.Name, workItem?.Key, toStart.Task ?? DefaultTask),
            toStart.RetryLimit ?? RunLimits.DefaultRetryLimit,
            PackageHosts: project.PackageHosts,
            PreviewAddress: toStart.PreviewAddress);
        await outbox.SendAsync(run);
        await outbox.SaveChangesAndFlushMessagesAsync(cancellation);
        return Results.Accepted($"/runs/{run.RunId}",
            new TestRunStarted(run.RunId, agent.Id, agent.Level, phase.Sandbox, workItem?.Id, workItem?.Key));
    }
}
