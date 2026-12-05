namespace Sofa.Contracts.Code;

public sealed record MergeAnswer(PullRequestOfWorkItem PullRequest, MergeRefusal Refusal, string Why, string? Head = null);
