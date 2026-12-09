using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Execution;
using Sofa.Execution.Data;
using Sofa.Execution.Runs;
using Wolverine.EntityFrameworkCore;

namespace Sofa.Execution.Runners;

public static class RunnerEndpoints
{
    public static IEndpointRouteBuilder MapRunners(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/workspaces/{workspaceId:guid}/users/{userId:guid}/runners", RunnersSeenBy);
        endpoints.MapGet("/workspaces/{workspaceId:guid}/runners", async (Guid workspaceId, ExecutionDb db, CancellationToken cancellation) =>
            (await db.Runners.AsNoTracking().Where(r => r.WorkspaceId == workspaceId).OrderBy(r => r.Name).ToListAsync(cancellation))
            .Select(runner => runner.Details)
            .ToList());
        endpoints.MapGet("/runners/{runnerId:guid}/sign-in", RunnerToSignIn);
        endpoints.MapPut("/runners/{runnerId:guid}/sign-in", RecordSignIn);
        return endpoints;
    }

    private static async Task<List<RunnerDetails>> RunnersSeenBy(
        Guid workspaceId, Guid userId, ExecutionDb db, IdentityTeams identity, CancellationToken cancellation)
    {
        var (admin, teams) = await identity.StandingOfAsync(userId, workspaceId, cancellation);
        var runners = await db.Runners.AsNoTracking()
            .Where(r => r.WorkspaceId == workspaceId
                        && (r.OwnerUserId == userId || (r.OwnerTeamId != null && (admin || teams.Contains(r.OwnerTeamId.Value)))))
            .ToListAsync(cancellation);
        return runners
            .Where(runner => RunnerRules.IsSeenBy(runner, userId, teams, admin))
            .OrderBy(runner => runner.Owner.Kind).ThenBy(runner => runner.Name).ThenBy(runner => runner.CreatedAt)
            .Select(runner => runner.Details)
            .ToList();
    }

    private static async Task<IResult> RunnerToSignIn(Guid runnerId, ExecutionDb db, CancellationToken cancellation) =>
        await db.Runners.FindAsync([runnerId], cancellation) is { } runner
            ? Results.Ok(new RunnerToSignIn(runner.Id, runner.WorkspaceId, runner.Name, runner.Kind, runner.WorkerVolume, runner.Vendor))
            : Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Sofa has no such Runner.");

    private static async Task<IResult> RecordSignIn(
        Guid runnerId,
        SignInSeen seen,
        IDbContextOutbox<ExecutionDb> outbox,
        TimeProvider time,
        ILogger<SignInSeen> logger,
        CancellationToken cancellation)
    {
        var runner = await outbox.DbContext.Runners.FindAsync([runnerId], cancellation);
        if (runner is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Sofa has no such Runner.");
        }

        if (runner.Kind != RunnerKind.Subscription)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Only a subscription Runner signs in; an API key Runner has its key.");
        }

        runner.Saw(seen, time.GetUtcNow());
        if (runner.SignInSeen is { } signInSeen)
        {
            await outbox.PublishAsync(signInSeen);
        }

        await outbox.SaveChangesAndFlushMessagesAsync(cancellation);
        logger.LogInformation("Subscription Runner {RunnerId} is {SignedIn}, until {EndsAt}",
            runner.Id, runner.SignedIn ? "signed in" : "not signed in", runner.SignInEndsAt);
        return Results.Ok(runner.Details);
    }
}
