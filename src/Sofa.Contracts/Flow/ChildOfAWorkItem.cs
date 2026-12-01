namespace Sofa.Contracts.Flow;

public sealed record ChildOfAWorkItem(
    Guid Id,
    string Key,
    string Title,
    WorkItemState State,
    PhaseName? Phase,
    WaitDetails? Waiting,
    WorkItemPullRequest? PullRequest,
    IReadOnlyList<string> BlockedBy);
