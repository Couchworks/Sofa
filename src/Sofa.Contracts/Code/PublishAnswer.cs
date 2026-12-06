namespace Sofa.Contracts.Code;

public sealed record PublishAnswer(
    Guid PublishId, Guid WorkspaceId, PublishOutcome Outcome, string? PullRequestUrl, string? MergeCommit = null, string? Why = null);
