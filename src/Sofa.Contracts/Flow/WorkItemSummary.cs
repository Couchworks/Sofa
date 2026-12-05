namespace Sofa.Contracts.Flow;

public sealed record WorkItemSummary(
    Guid Id,
    string Key,
    string Title,
    Guid RequestId,
    RequestRef Request,
    Guid? DelegatingUserId,
    DateTimeOffset OpenedAt,
    WorkItemState State,
    PhaseName? Phase,
    Track? Track,
    string? RootKey = null,
    string ProjectKey = "",
    WaitDetails? Waiting = null,
    DateTimeOffset? DoneAt = null,
    string? PreviewAddress = null,
    string? FollowsUpKey = null);
