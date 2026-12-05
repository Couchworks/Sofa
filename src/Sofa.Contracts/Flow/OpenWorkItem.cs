namespace Sofa.Contracts.Flow;

public sealed record OpenWorkItem(
    Guid RequestId, Guid WorkspaceId, Guid ProjectId, string Title, RequestRef Request, Guid? DelegatingUserId, ValidationMode? ValidationMode = null,
    Guid? Corrects = null);
