namespace Sofa.Flow.Runs;

public sealed record IntegrationInBrief(
    string? PullRequestUrl, string OwnBranch, string MergesIn, bool OnTheRoot, IReadOnlyList<string>? BlockingBranches = null);
