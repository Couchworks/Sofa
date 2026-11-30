namespace Sofa.Contracts.Code;

public sealed record MakeIntegrationBranch(Guid WorkspaceId, Guid ProjectId, string RootKey, string Branch);

public sealed record IntegrationBranchMade(Guid WorkspaceId, Guid ProjectId, string RootKey, string Branch);

public sealed record QueueForMerge(Guid WorkspaceId, Guid ProjectId, string WorkItemKey, string Repository, long Number, string IntoBranch);

public sealed record OpenIntegrationPullRequest(
    Guid WorkspaceId, Guid ProjectId, string RootKey, string Title, string Branch, string Body);

public static class IntegrationBranches
{
    public static string Of(string rootKey) => OwnBranches.Prefix + rootKey;
}
