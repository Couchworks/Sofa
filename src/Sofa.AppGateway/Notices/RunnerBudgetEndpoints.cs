using Microsoft.AspNetCore.Http.HttpResults;
using Sofa.AppGateway.Access;
using Sofa.AppGateway.Execution;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Notices;
using Wolverine;

namespace Sofa.AppGateway.Notices;

public static class RunnerBudgetEndpoints
{
    public static RouteGroupBuilder MapRunnerBudgets(this RouteGroupBuilder workspace)
    {
        workspace.MapGet("/runners/budgets", BudgetsSeenBy)
            .WithName("GetRunnerBudgets")
            .WithSummary("The monthly budget of each Runner the signed-in User sees that has one, with its estimated cost this calendar month (UTC).");

        workspace.MapPut("/runners/{runnerId:guid}/budget", SetBudget)
            .WithName("SetRunnerBudget")
            .WithSummary("Sets the Runner's monthly budget in dollars, or clears it when empty. It warns in the Inbox at 80% and 100% and holds no Run back.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return workspace;
    }

    private static async Task<List<RunnerBudgetSummary>> BudgetsSeenBy(
        SignedInWorkspaceUser user, ExecutionClient execution, NoticesClient notices, CancellationToken cancellation)
    {
        var seen = (await execution.RunnersSeenBy(user, cancellation)).Select(runner => runner.Id).ToHashSet();
        return [.. (await notices.BudgetsAsync(user.WorkspaceId, cancellation)).Where(budget => seen.Contains(budget.RunnerId))];
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> SetBudget(
        Guid runnerId, BudgetChange change, SignedInWorkspaceUser user, IMessageBus bus, CancellationToken cancellation)
    {
        var answer = await bus.InvokeAsync<RunnerAnswer>(
            new SetRunnerBudget(user.WorkspaceId, runnerId, change.MonthlyBudget, user.UserId), cancellation, ExecutionClient.AnswersWithin);
        return RunnerRefusals.ProblemOf(answer) is { } refused ? refused : TypedResults.NoContent();
    }
}
