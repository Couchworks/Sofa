using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Notices;
using Sofa.Notices.Data;
using Sofa.Notices.Usage;

namespace Sofa.Notices.Budgets;

public static class BudgetSpending
{
    public static IQueryable<UsageDay> RunnersDaysIn(NoticesDb db, Guid workspaceId, DateOnly month) =>
        db.UsageDays.AsNoTracking()
            .Where(d => d.WorkspaceId == workspaceId && d.KeptBy == UsageBreakdown.Runner && d.Day >= month && d.Day < month.AddMonths(1));

    public static Task<decimal> SpentAsync(NoticesDb db, Guid workspaceId, Guid runnerId, DateOnly month, CancellationToken cancellation) =>
        RunnersDaysIn(db, workspaceId, month).Where(d => d.SubjectId == runnerId).SumAsync(d => d.Figures.Cost, cancellation);

    public static async Task<IReadOnlyList<Inbox.InboxItem>> WarnAsync(
        NoticesDb db, Guid workspaceId, Guid runnerId, Guid runId, DateOnly day, decimal cost, DateTimeOffset now, CancellationToken cancellation)
    {
        var month = BudgetRules.MonthOf(day);
        if (month != BudgetRules.MonthOf(UsageRules.DayOf(now)) || await db.RunnerBudgets.FindAsync([runnerId], cancellation) is not { } budget)
        {
            return [];
        }

        var spent = await SpentAsync(db, workspaceId, runnerId, month, cancellation) + cost;
        var warnings = budget.Hear(month, spent).Select(percent => BudgetRules.WarningOf(budget, percent, spent, runId, now)).ToList();
        db.InboxItems.AddRange(warnings);
        return warnings;
    }
}
