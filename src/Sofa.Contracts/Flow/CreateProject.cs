namespace Sofa.Contracts.Flow;

public sealed record CreateProject(
    Guid ProjectId,
    Guid WorkspaceId,
    string Key,
    string Name,
    RequestProviderBinding Requests,
    CodeProviderBinding Code);
