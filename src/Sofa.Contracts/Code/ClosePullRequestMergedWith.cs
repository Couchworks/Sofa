namespace Sofa.Contracts.Code;

public sealed record ClosePullRequestMergedWith(
    Guid WorkspaceId, Guid ProjectId, string WorkItemKey, string Repository, long Number, string MergedWithKey, string MergedWithUrl);
