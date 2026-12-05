namespace Sofa.Contracts.Code;

public sealed record PullRequestMerged(PullRequestOfWorkItem PullRequest, GitHubMerger? MergedBy = null) : IPullRequestEvent;
