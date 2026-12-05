namespace Sofa.Contracts.Flow;

public sealed record AddABlock(Guid WorkspaceId, string ProjectKey, string WorkItemKey, string BlockingKey, Guid ByUserId);
