namespace Sofa.Contracts.Flow;

public sealed record LeaveFixesAsIs(Guid WorkspaceId, string ProjectKey, string WorkItemKey, Guid ByUserId);
