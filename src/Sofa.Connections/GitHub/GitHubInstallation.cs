namespace Sofa.Connections.GitHub;

public sealed record GitHubInstallation(
    long Id, GitHubAccount Account, DateTimeOffset? SuspendedAt, Dictionary<string, string>? Permissions = null, List<string>? Events = null);
