namespace Sofa.Contracts.Execution;

public sealed record LimitRunsAtOnce(Guid WorkspaceId, Guid RunnerId, int RunsAtOnce, Guid ByUserId, bool ByAnAdmin);
