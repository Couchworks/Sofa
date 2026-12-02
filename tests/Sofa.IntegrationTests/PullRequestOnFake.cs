namespace Sofa.IntegrationTests;

public sealed record PullRequestOnFake(
    string Title, string HeadBranch, bool Merged, bool Closed, string BaseBranch = "main", bool Mergeable = true, int NotWorkedOutFor = 0,
    string? HeadSha = null, string? MergeCommitSha = null, long Number = 0, string Url = "", string Body = "");
