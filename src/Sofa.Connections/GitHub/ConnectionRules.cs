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

    public static List<ConnectionRepository> RepositoriesOf(IEnumerable<InstallationRepository> repositories) =>
        repositories
            .OrderBy(repository => repository.FullName, StringComparer.OrdinalIgnoreCase)
            .Select(repository => new ConnectionRepository(repository.FullName, repository.Private))
            .ToList();
}
