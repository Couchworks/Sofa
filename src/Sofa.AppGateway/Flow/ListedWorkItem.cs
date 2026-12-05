using Sofa.Contracts.Flow;

namespace Sofa.AppGateway.Flow;

public sealed record ListedWorkItem(
    string Key,
    string Title,
    string ProjectKey,
    Guid RequestId,
    RequestRef Request,
    DelegatingUser? DelegatedBy,
    DateTimeOffset OpenedAt,
    WorkItemState State,
    PhaseName? Phase,
    Track? Track,
    string? RootKey,
    WaitDetails? Waiting,
    DateTimeOffset? DoneAt,
    string? PreviewAddress,
    string? FollowsUpKey = null);
