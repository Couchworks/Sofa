namespace Sofa.Contracts.Connections;

public sealed record InstallationTokenAsked(
    IReadOnlyList<string>? Repositories = null,
    IReadOnlyDictionary<string, string>? Permissions = null);
