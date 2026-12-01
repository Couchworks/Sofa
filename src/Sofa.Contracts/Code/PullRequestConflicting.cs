namespace Sofa.Contracts.Code;

public sealed record PullRequestConflicting(PullRequestOfWorkItem PullRequest) : IPullRequestEvent;
