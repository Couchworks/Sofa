namespace Sofa.Contracts.Code;

public sealed record TakeOffTheMergeQueue(Guid WorkspaceId, Guid ProjectId, string WorkItemKey, string Repository, long Number);
