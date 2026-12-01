namespace Sofa.Contracts.Execution;

public sealed record StopRun(Guid WorkspaceId, Guid RunId, Guid ByUserId);
