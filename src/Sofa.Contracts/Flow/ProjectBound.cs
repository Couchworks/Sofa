namespace Sofa.Contracts.Flow;

public sealed record ProjectBound(
    Guid ProjectId, Guid WorkspaceId, string Key, RequestProviderBinding? Requests, CodeProviderBinding? Code, long Version,
    string? PreviewEnvironment = null, KnowledgeBinding? Knowledge = null);
