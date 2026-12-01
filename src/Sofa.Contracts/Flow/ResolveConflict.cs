namespace Sofa.Contracts.Flow;

public sealed record ResolveConflict(Guid WorkspaceId, string ProjectKey, string WorkItemKey, Guid ByUserId);
