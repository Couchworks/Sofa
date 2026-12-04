namespace Sofa.Contracts.Code;

public sealed record PullRequestHeadSeen(Guid WorkspaceId, Guid ProjectId, string ProjectKey, string WorkItemKey, string Commit);
