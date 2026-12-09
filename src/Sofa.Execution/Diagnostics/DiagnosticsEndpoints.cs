using Sofa.Contracts.Execution;
using Sofa.Execution.Data;
using Sofa.Execution.Runners;
using Sofa.Execution.Runs;
using Wolverine.EntityFrameworkCore;

namespace Sofa.Execution.Diagnostics;

public static class DiagnosticsEndpoints
{
    public static IEndpointRouteBuilder MapDiagnostics(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/diagnostics/run-tokens", IssueRunTokenForAMadeUpRun);
        endpoints.MapPost("/diagnostics/stub-runners", AddAStubRunnerOfAnyVendor);
        return endpoints;
    }

    private static async Task<IResult> IssueRunTokenForAMadeUpRun(
        RunTokenAsked asked, IdentityRunTokens runTokens, CancellationToken cancellation)
    {
        var runId = Guid.CreateVersion7();
        return await runTokens.RequestAsync(runId, asked.AgentId, cancellation) switch
        {
            RunTokenOutcome.Issued issued => Results.Ok(new RunTokenForMadeUpRun(runId, asked.AgentId, issued.Token, issued.ValidFor)),
            RunTokenOutcome.Refused refused => Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: refused.Reason),
            _ => throw new InvalidOperationException("A Run token is either issued or refused."),
        };
    }

    private static async Task<IResult> AddAStubRunnerOfAnyVendor(
        StubRunnerToAdd toAdd, IDbContextOutbox<ExecutionDb> outbox, TimeProvider time, CancellationToken cancellation)
    {
        var runnerId = Guid.CreateVersion7();
        var runner = new Runner
        {
            Id = runnerId,
            WorkspaceId = toAdd.WorkspaceId,
            Name = toAdd.Name,
            Kind = RunnerKind.Subscription,
            Vendor = toAdd.Vendor,
            OwnerUserId = toAdd.UserId,
            RunsAtOnce = RunnerLimits.DefaultRunsAtOnceOf(RunnerKind.Subscription, toAdd.Vendor),
            WorkerVolume = RunnerRules.WorkerVolumeOf(runnerId),
            CreatedAt = time.GetUtcNow(),
        };
        outbox.DbContext.Runners.Add(runner);
        await outbox.SaveChangesAndFlushMessagesAsync(cancellation);
        return Results.Created($"/runners/{runner.Id}", runner.Details);
    }
}
