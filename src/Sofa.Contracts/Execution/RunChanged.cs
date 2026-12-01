namespace Sofa.Contracts.Execution;

public sealed record RunChanged(Guid RunId, Guid WorkspaceId, Guid WorkItemId, RunState State);
