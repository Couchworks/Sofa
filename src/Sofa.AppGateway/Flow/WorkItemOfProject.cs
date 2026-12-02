using Sofa.Contracts.Flow;

namespace Sofa.AppGateway.Flow;

public sealed record WorkItemOfProject(
    string Key,
    string Title,
    Guid RequestId,
    RequestRef Request,
    DelegatingUser? DelegatedBy,
    DateTimeOffset OpenedAt,
    WorkItemState State,
    PhaseName? Phase,
    Track? Track,
    string? RootKey);
