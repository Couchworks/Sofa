using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Execution;
using Sofa.Execution.Data;

namespace Sofa.Execution.Runs;

public static class RunEndpoints
{
    public const int MostRunsListed = 100;

    public static IEndpointRouteBuilder MapRuns(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/workspaces/{workspaceId:guid}/runs", RunsOf);
        endpoints.MapGet("/workspaces/{workspaceId:guid}/runs/{runId:guid}", async (
            Guid workspaceId, Guid runId, ExecutionDb db, CancellationToken cancellation) =>
            await db.Runs.AsNoTracking().SingleOrDefaultAsync(r => r.WorkspaceId == workspaceId && r.Id == runId, cancellation) is { } run
                ? Results.Ok(run.Details)
                : Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such Run."));
        endpoints.MapGet("/workspaces/{workspaceId:guid}/figures", FiguresOf);
        endpoints.MapGet("/runs/ended", Ended);
        return endpoints;
    }

    private static async Task<List<RunEnded>> Ended(ExecutionDb db, CancellationToken cancellation) =>
        (await db.Runs.AsNoTracking()
            .Where(r => r.StartedAt != null && r.State != RunState.Waiting && r.State != RunState.Running && (r.OutputEnded || !r.EndedByItsAgent))
            .ToListAsync(cancellation))
        .Select(run => run.Ended)
        .ToList();

    private static async Task<WorkItemFigures> FiguresOf(
        Guid workspaceId, [FromQuery] Guid[] workItemId, ExecutionDb db, CancellationToken cancellation) =>
        FiguresTotal.Of(await db.Runs.AsNoTracking()
            .Where(r => r.WorkspaceId == workspaceId && workItemId.Contains(r.WorkItemId) && r.StartedAt != null
                && r.State != RunState.Waiting && r.State != RunState.Running)
            .Select(r => r.Figures)
            .ToListAsync(cancellation));

    private static async Task<List<RunDetails>> RunsOf(
        Guid workspaceId, [FromQuery] RunState[]? state, ExecutionDb db, CancellationToken cancellation) =>
        (await db.Runs.AsNoTracking()
            .Where(r => r.WorkspaceId == workspaceId && (state == null || state.Length == 0 || state.Contains(r.State)))
            .OrderByDescending(r => r.QueuedAt)
            .Take(MostRunsListed)
            .ToListAsync(cancellation))
        .Select(run => run.Details with { Brief = null })
        .ToList();
}
