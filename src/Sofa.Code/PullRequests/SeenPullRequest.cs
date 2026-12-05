using Sofa.Contracts.Code;

namespace Sofa.Code.PullRequests;

public sealed record SeenPullRequest(
    string Title, string Url, string HeadBranch, string BaseBranch, string DefaultBranch, PullRequestState State, DateTimeOffset At,
    string? HeadSha = null, GitHubMerger? MergedBy = null);
