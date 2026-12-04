using Sofa.Connections.Data;
using Sofa.Contracts.Connections;

namespace Sofa.Connections.GitHub;

public static class ConnectionRules
{
    public const string NoGitHubAppYet = "Sofa's GitHub App hasn't been created yet.";

    public static GitHubAppStatus StatusOf(GitHubApp? app, Uri gitHubWebAddress, PublicAddress publicAddress) =>
        new(
            Created: app is not null,
            Name: app?.Name,
            HtmlUrl: app?.HtmlUrl,
            InstallUrl: app is null ? null : new Uri(gitHubWebAddress, $"apps/{app.Slug}/installations/new").ToString(),
            PublicAddress: publicAddress.Address.ToString(),
            GitHubCanReachPublicAddress: publicAddress.GitHubCanReachIt);

    public static GitHubAppBot BotOf(GitHubApp app) => new($"{app.Slug}[bot]");

    public static string? ProblemIssuingATokenFor(Connection connection, GitHubApp? app) =>
        connection.SuspendedAt is not null ? "The Connection's installation is suspended on GitHub."
        : app is null ? NoGitHubAppYet
        : null;

    public static List<string> MissingGrants(IReadOnlyDictionary<string, string> permissions, IReadOnlyList<string> events) =>
    [
        .. SofasGitHubGrants.Permissions
            .Where(asked => !SofasGitHubGrants.AccountPermissionsNoInstallationLists.Contains(asked.Key))
            .Where(asked => !Grants(permissions.GetValueOrDefault(asked.Key), asked.Value))
            .Select(asked => $"{Named(asked.Key)}: {asked.Value}"),
        .. SofasGitHubGrants.Events.Except(events).Select(e => $"the {e} event"),
    ];

    private static bool Grants(string? granted, string asked) => granted == asked || granted == "write" && asked == "read";

    private static string Named(string permission) => char.ToUpperInvariant(permission[0]) + permission[1..].Replace('_', ' ');

    public static List<ConnectionRepository> RepositoriesOf(IEnumerable<InstallationRepository> repositories) =>
        repositories
            .OrderBy(repository => repository.FullName, StringComparer.OrdinalIgnoreCase)
            .Select(repository => new ConnectionRepository(repository.FullName, repository.Private))
            .ToList();
}
