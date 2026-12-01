namespace Sofa.Contracts.Connections;

public sealed record StartGitHubAppCreation(Guid WorkspaceId, string? Organisation, string? Name, string State);
