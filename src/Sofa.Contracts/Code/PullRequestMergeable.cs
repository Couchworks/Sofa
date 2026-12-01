namespace Sofa.Contracts.Code;

public sealed record PullRequestMergeable(PullRequestOfWorkItem PullRequest) : IPullRequestEvent;
