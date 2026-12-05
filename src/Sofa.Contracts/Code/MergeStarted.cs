namespace Sofa.Contracts.Code;

public sealed record MergeStarted(PullRequestOfWorkItem PullRequest) : IPullRequestEvent;
