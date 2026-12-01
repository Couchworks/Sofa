namespace Sofa.Contracts.Code;

public sealed record PullRequestOfWorkItem(
    Guid WorkspaceId,
    Guid ProjectId,
    string ProjectKey,
    string WorkItemKey,
    string Repository,
    long Number,
    string Title,
    string Url,
    string HeadBranch,
    string BaseBranch,
    bool IntoDefaultBranch,
    PullRequestState State,
    DateTimeOffset OpenedAt,
    DateTimeOffset? ClosedAt);
