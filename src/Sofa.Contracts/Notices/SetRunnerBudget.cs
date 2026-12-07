namespace Sofa.Contracts.Notices;

public sealed record SetRunnerBudget(Guid WorkspaceId, Guid RunnerId, decimal? MonthlyBudget, Guid ByUserId);
