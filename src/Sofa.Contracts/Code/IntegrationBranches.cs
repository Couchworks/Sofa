namespace Sofa.Contracts.Code;

public sealed record MakeIntegrationBranch(Guid WorkspaceId, Guid ProjectId, string RootKey, string Branch);

public sealed record IntegrationBranchAnswer(Guid WorkspaceId, Guid ProjectId, string RootKey, string Branch);

public sealed record QueueForMerge(Guid WorkspaceId, Guid ProjectId, string WorkItemKey, string Repository, long Number, string IntoBranch);

public sealed record OpenIntegrationPullRequest(
    Guid WorkspaceId, Guid ProjectId, string RootKey, string Title, string Branch, string Body);
