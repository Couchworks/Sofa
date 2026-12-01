namespace Sofa.Contracts.Connections;

public sealed record GitHubAppStatus(
    bool Created,
    string? Name,
    string? HtmlUrl,
    string? InstallUrl,
    string PublicAddress,
    bool GitHubCanReachPublicAddress);
