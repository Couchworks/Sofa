namespace Sofa.Contracts.Flow;

public sealed record RemoveABlock(Guid WorkspaceId, string ProjectKey, string WorkItemKey, string BlockingKey, Guid ByUserId);
