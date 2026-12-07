namespace Sofa.Contracts.Notices;

public sealed record RunnerBudgetSummary(Guid RunnerId, decimal MonthlyBudget, decimal SpentThisMonth);
