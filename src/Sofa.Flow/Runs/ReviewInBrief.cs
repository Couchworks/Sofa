namespace Sofa.Flow.Runs;

public sealed record ReviewInBrief(
    int Round,
    IReadOnlyList<FindingInBrief> ThisRound,
    IReadOnlyList<FindingInBrief> Earlier,
    int FixRound,
    int FixRounds,
    string? PullRequestUrl,
    IReadOnlyList<string> Reviewers);
