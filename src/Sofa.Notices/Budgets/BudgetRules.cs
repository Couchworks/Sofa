using System.Globalization;
using Sofa.Contracts.Execution;
using Sofa.Notices.Inbox;

namespace Sofa.Notices.Budgets;

public static class BudgetRules
{
    public const decimal LargestBudget = 1_000_000m;

    public static readonly IReadOnlyList<int> WarnsAtPercent = [80, 100];

    private static readonly CultureInfo Dollars = CultureInfo.GetCultureInfo("en-US");

    public static DateOnly MonthOf(DateOnly day) => new(day.Year, day.Month, 1);

    public static DateTimeOffset StartOfTheMonth(DateTimeOffset at) => new(at.UtcDateTime.Year, at.UtcDateTime.Month, 1, 0, 0, 0, TimeSpan.Zero);

    public static string? ProblemWith(decimal? monthlyBudget) => monthlyBudget switch
    {
        null => null,
        <= 0 => "A monthly budget is more than $0; leave it empty for none.",
        > LargestBudget => $"A monthly budget is at most {LargestBudget.ToString("C0", Dollars)}.",
        { } budget when decimal.Round(budget, 2) != budget => "A monthly budget is in whole cents.",
        _ => null,
    };

    public static IReadOnlyList<int> NewlyReached(RunnerBudget budget, DateOnly month, decimal spent)
    {
        var warnedAt = budget.WarnedInMonth == month ? budget.WarnedAtPercent : 0;
        return [.. WarnsAtPercent.Where(percent => percent > warnedAt && Reaches(spent, budget.MonthlyBudget, percent))];
    }

    public static int StillWarnedAfterChange(RunnerBudget budget, DateOnly month, decimal spent, decimal monthlyBudget) =>
        budget.WarnedInMonth == month
            ? WarnsAtPercent.LastOrDefault(percent => percent <= budget.WarnedAtPercent && Reaches(spent, monthlyBudget, percent))
            : 0;

    public static InboxItem WarningOf(RunnerBudget budget, int percent, decimal spent, Guid runId, DateTimeOffset at) => new()
    {
        Id = Guid.CreateVersion7(),
        WorkspaceId = budget.WorkspaceId,
        Kind = percent >= 100 ? InboxItemKind.RunnerBudgetSpent : InboxItemKind.RunnerBudgetNearlySpent,
        For = budget.Owner.Kind == RunnerOwnerKind.User ? InboxAudience.TheUser : InboxAudience.TheWorkspacesAdmins,
        UserId = budget.Owner.Kind == RunnerOwnerKind.User ? budget.Owner.Id : null,
        SubjectId = runId,
        ProjectId = Guid.Empty,
        ProjectKey = "",
        Title = percent >= 100 ? $"{budget.RunnerName} has spent its budget" : $"{budget.RunnerName} has spent {percent}% of its budget",
        Detail = $"It has spent ≈ {spent.ToString("C2", Dollars)} of its {budget.MonthlyBudget.ToString("C2", Dollars)} monthly budget " +
            $"in {at.UtcDateTime.ToString("MMMM yyyy", Dollars)}. Its Runs go on, as a budget only warns.",
        Url = InboxEndpoints.RunnersPage,
        RaisedAt = at,
    };

    public static bool IsShown(InboxItem item, DateTimeOffset now) =>
        item.Kind is not (InboxItemKind.RunnerBudgetNearlySpent or InboxItemKind.RunnerBudgetSpent) || item.RaisedAt >= StartOfTheMonth(now);

    private static bool Reaches(decimal spent, decimal monthlyBudget, int percent) => spent * 100 >= monthlyBudget * percent;
}
