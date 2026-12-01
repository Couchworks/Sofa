namespace Sofa.Contracts.Code;

public interface IPullRequestEvent
{
    PullRequestOfWorkItem PullRequest { get; }
}
