using Microsoft.AspNetCore.Http.HttpResults;
using Sofa.AppGateway.Access;
using Sofa.AppGateway.Connections;
using Sofa.Contracts.Connections;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Wolverine;

namespace Sofa.AppGateway.Execution;

public static class RunnerEndpoints
{
    public static RouteGroupBuilder MapRunners(this RouteGroupBuilder workspace)
    {
        workspace.MapGet("/runners", (SignedInWorkspaceUser user, ExecutionClient execution, CancellationToken cancellation) =>
                execution.RunnersSeenBy(user, cancellation))
            .WithName("GetRunners")
            .WithSummary("The signed-in User's personal Runners and their Teams' Runners; an Admin sees every team Runner.");

        workspace.MapPost("/runners/subscription", AddSubscriptionRunner)
            .WithName("AddSubscriptionRunner")
            .WithSummary("Adds a personal Runner on the signed-in User's own subscription of a vendor, Anthropic unless it says, signed in later on the box with `sofa runner login`. An OpenAI one runs one Run at once.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        workspace.MapPost("/runners/api-key", AddApiKeyRunner)
            .WithName("AddApiKeyRunner")
            .WithSummary("Adds a Runner on an API key of a vendor, Anthropic unless it says, personal or, for an Admin, the Team's. The key is never returned.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        workspace.MapPut("/runners/{runnerId:guid}/runs-at-once", LimitRunsAtOnce)
            .WithName("LimitRunsAtOnce")
            .WithSummary("Changes how many Runs the Runner runs at once.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return workspace;
    }

    private static async Task<Results<Created<RunnerDetails>, ProblemHttpResult>> AddSubscriptionRunner(
        NewSubscriptionRunner runner, SignedInWorkspaceUser user, ExecutionClient execution, IMessageBus bus, CancellationToken cancellation)
    {
        var runnerId = Guid.CreateVersion7();
        var vendor = runner.Vendor ?? Vendor.Anthropic;
        var command = new CreateRunner(runnerId, user.WorkspaceId, runner.Name ?? "", RunnerKind.Subscription, vendor,
            user.UserId, runner.RunsAtOnce ?? RunnerLimits.DefaultRunsAtOnceOf(RunnerKind.Subscription, vendor), ApiKeyId: null);
        return await CreateAsync(command, runnerId, user, execution, bus, cancellation);
    }

    private static async Task<Results<Created<RunnerDetails>, ProblemHttpResult>> AddApiKeyRunner(
        NewApiKeyRunner runner,
        SignedInWorkspaceUser user,
        ConnectionsClient connections,
        ExecutionClient execution,
        IMessageBus bus,
        CancellationToken cancellation)
    {
        var vendor = runner.Vendor ?? Vendor.Anthropic;
        var saved = await connections.SaveApiKey(user.WorkspaceId, new ApiKeyToSave(vendor, runner.ApiKey ?? ""), cancellation);
        if (saved.Value is not { } apiKey)
        {
            return TypedResults.Problem(statusCode: saved.Status, title: saved.Problem);
        }

        var runnerId = Guid.CreateVersion7();
        var name = runner.Name ?? "";
        var runsAtOnce = runner.RunsAtOnce ?? RunnerLimits.DefaultRunsAtOnce;
        object command = runner.ForTheTeam
            ? new CreateTeamRunner(runnerId, user.WorkspaceId, name, vendor, user.UserId, runsAtOnce, apiKey.ApiKeyId)
            : new CreateRunner(runnerId, user.WorkspaceId, name, RunnerKind.ApiKey, vendor, user.UserId, runsAtOnce, apiKey.ApiKeyId);
        return await CreateAsync(command, runnerId, user, execution, bus, cancellation);
    }

    private static async Task<Results<Ok<RunnerDetails>, ProblemHttpResult>> LimitRunsAtOnce(
        Guid runnerId, RunsAtOnceChange change, SignedInWorkspaceUser user, ExecutionClient execution, IMessageBus bus,
        CancellationToken cancellation)
    {
        var answer = await bus.InvokeAsync<RunnerAnswer>(
            new LimitRunsAtOnce(user.WorkspaceId, runnerId, change.RunsAtOnce, user.UserId), cancellation, ExecutionClient.AnswersWithin);
        if (RunnerRefusals.ProblemOf(answer) is { } refused)
        {
            return refused;
        }

        return TypedResults.Ok((await execution.RunnersSeenBy(user, cancellation)).Single(runner => runner.Id == runnerId));
    }

    private static async Task<Results<Created<RunnerDetails>, ProblemHttpResult>> CreateAsync(
        object command, Guid runnerId, SignedInWorkspaceUser user, ExecutionClient execution, IMessageBus bus, CancellationToken cancellation)
    {
        var answer = await bus.InvokeAsync<RunnerAnswer>(command, cancellation, ExecutionClient.AnswersWithin);
        if (RunnerRefusals.ProblemOf(answer) is { } refused)
        {
            return refused;
        }

        var created = (await execution.RunnersSeenBy(user, cancellation)).Single(runner => runner.Id == runnerId);
        return TypedResults.Created((string?)null, created);
    }
}
