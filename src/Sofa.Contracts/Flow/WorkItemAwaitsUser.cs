namespace Sofa.Contracts.Flow;

public sealed record WorkItemAwaitsUser(
    Guid WaitId,
    Guid WorkspaceId,
    Guid ProjectId,
    string ProjectKey,
    Guid WorkItemId,
    string WorkItemKey,
    string Title,
    Guid UserId,
    WaitKind Kind,
    string Why,
    string Url,
    DateTimeOffset Since,
    string? RootKey = null);
