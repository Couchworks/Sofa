namespace Sofa.Contracts.Flow;

public sealed record WorkItemReachedMainBranch(Guid WorkItemId, Guid WorkspaceId, Guid RequestId, string Key, bool RequestDone = true);
