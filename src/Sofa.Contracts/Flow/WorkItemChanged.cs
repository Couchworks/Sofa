namespace Sofa.Contracts.Flow;

public sealed record WorkItemChanged(Guid WorkspaceId, Guid ProjectId, string ProjectKey, Guid WorkItemId, string WorkItemKey);
