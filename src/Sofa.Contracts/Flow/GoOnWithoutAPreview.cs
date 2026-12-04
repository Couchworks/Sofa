namespace Sofa.Contracts.Flow;

public sealed record GoOnWithoutAPreview(Guid WorkspaceId, string ProjectKey, string WorkItemKey, Guid ByUserId);
