using Sofa.Contracts.Execution;

namespace Sofa.Notices.Budgets;

public sealed class RunnerBudget
{
    public required Guid RunnerId { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required string RunnerName { get; set; }

    public required RunnerOwner Owner { get; init; }

    public required decimal MonthlyBudget { get; set; }

    public DateOnly? WarnedInMonth { get; set; }

    public int WarnedAtPercent { get; set; }

    public uint Version { get; private set; }

    public IReadOnlyList<int> Hear(DateOnly month, decimal spent)
    {
        var reached = BudgetRules.NewlyReached(this, month, spent);
        if (reached.Count > 0)
        {
            WarnedInMonth = month;
            WarnedAtPercent = reached[^1];
        }

        return reached;
    }

    public void Change(decimal monthlyBudget, DateOnly month, decimal spent)
    {
        WarnedAtPercent = BudgetRules.StillWarnedAfterChange(this, month, spent, monthlyBudget);
        WarnedInMonth = WarnedAtPercent > 0 ? month : null;
        MonthlyBudget = monthlyBudget;
    }
}
