namespace Sofa.Code.GitHub;

public sealed record PullRequestOnGitHub(
    long Number, string? Title, string? HtmlUrl, string? State, bool Merged, BranchOnGitHub? Head, BranchOnGitHub? Base,
    DateTimeOffset? CreatedAt, DateTimeOffset? ClosedAt, bool? Mergeable = null, string? MergeCommitSha = null, AccountOnGitHub? MergedBy = null,
    string? Body = null);
