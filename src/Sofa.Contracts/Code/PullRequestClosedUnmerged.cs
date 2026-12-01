namespace Sofa.Contracts.Code;

public sealed record PullRequestClosedUnmerged(PullRequestOfWorkItem PullRequest) : IPullRequestEvent;
