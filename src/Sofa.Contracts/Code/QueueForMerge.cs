namespace Sofa.Contracts.Code;

public sealed record QueueForMerge(
    Guid WorkspaceId, Guid ProjectId, string WorkItemKey, string Repository, long Number, string IntoBranch, string? ExpectedHead = null);
