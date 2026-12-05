using Sofa.Contracts.Code;

namespace Sofa.Code.PullRequests;

public sealed class KeptPullRequest
{
    public required Guid Id { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required Guid ProjectId { get; init; }

    public required string ProjectKey { get; init; }

    public required Guid ConnectionId { get; init; }

    public required string Repository { get; init; }

    public required long Number { get; init; }

    public required string WorkItemKey { get; set; }

    public required string Title { get; set; }

    public required string Url { get; set; }

    public required string HeadBranch { get; set; }

    public required string BaseBranch { get; set; }

    public required string DefaultBranch { get; set; }

    public PullRequestState State { get; set; }

    public required DateTimeOffset OpenedAt { get; init; }

    public DateTimeOffset? ClosedAt { get; set; }

    public bool? Merges { get; set; }

    public string? HeadSha { get; set; }

    public string? DeploymentsReadOfCommit { get; set; }

    public long? MergedByAccountId { get; set; }

    public string? MergedByLogin { get; set; }

    public GitHubMerger? Merger => MergedByAccountId is { } id && MergedByLogin is { } login ? new GitHubMerger(id, login) : null;

    public PullRequestOfWorkItem AsRead => new(
        WorkspaceId, ProjectId, ProjectKey, WorkItemKey, Repository, Number, Title, Url, HeadBranch, BaseBranch,
        IntoDefaultBranch: DefaultBranch != "" && BaseBranch == DefaultBranch, State, OpenedAt, ClosedAt);
}
