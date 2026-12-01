namespace Sofa.Contracts.Code;

public sealed record PullRequestOpened(PullRequestOfWorkItem PullRequest) : IPullRequestEvent;
