using Sofa.Contracts.Code;

namespace Sofa.Code.GitHub;

public sealed record PullRequestChanged(
    string Action, string Repository, long Number, string Title, string Url, string HeadBranch, string BaseBranch, string DefaultBranch,
    bool Open, bool Merged, DateTimeOffset At, string? HeadSha = null, string? MergeCommitSha = null, GitHubMerger? MergedBy = null);
