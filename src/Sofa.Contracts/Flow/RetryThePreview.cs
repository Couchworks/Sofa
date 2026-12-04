namespace Sofa.Contracts.Flow;

public sealed record RetryThePreview(Guid WorkspaceId, string ProjectKey, string WorkItemKey, Guid ByUserId);
