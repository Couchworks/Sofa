namespace Sofa.Contracts.Execution;

public sealed record RetryRun(Guid WorkspaceId, Guid RunId, Guid ByUserId);
