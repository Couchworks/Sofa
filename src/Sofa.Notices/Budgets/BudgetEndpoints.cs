using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Notices;
using Sofa.Notices.Data;
using Sofa.Notices.Usage;

namespace Sofa.Notices.Budgets;

public static class BudgetEndpoints
{
    public static IEndpointRouteBuilder MapBudgets(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/workspaces/{workspaceId:guid}/runners/budgets", BudgetsOfAsync);
        return endpoints;
    }

    private static async Task<List<RunnerBudgetSummary>> BudgetsOfAsync(Guid workspaceId, NoticesDb db, TimeProvider time, CancellationToken cancellation)
    {
        var month = BudgetRules.MonthOf(UsageRules.DayOf(time.GetUtcNow()));
        var budgets = await db.RunnerBudgets.AsNoTracking().Where(b => b.WorkspaceId == workspaceId).ToListAsync(cancellation);
        var spent = await BudgetSpending.RunnersDaysIn(db, workspaceId, month)
            .GroupBy(d => d.SubjectId)
            .Select(runner => new { RunnerId = runner.Key, Cost = runner.Sum(d => d.Figures.Cost) })
            .ToDictionaryAsync(runner => runner.RunnerId, runner => runner.Cost, cancellation);
        return [.. budgets.Select(budget => new RunnerBudgetSummary(budget.RunnerId, budget.MonthlyBudget, spent.GetValueOrDefault(budget.RunnerId)))];
    }
}
