using Sofa.Connections.Data;
using Sofa.Connections.GitHub;

namespace Sofa.UnitTests.Connections.GitHub;

public class ConnectionRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
    private static readonly PublicAddress Tunnel = new(new Uri("https://sofa.example.com/"));

    private static readonly GitHubApp App = new()
    {
        Id = 1, Slug = "sofa-couchworks", Name = "Sofa Couchworks", OwnerLogin = "Couchworks", HtmlUrl = "https://github.com/apps/sofa-couchworks",
        ClientId = "Iv1.client", SealedPrivateKey = "sealed", SealedWebhookSecret = "sealed", SealedClientSecret = "sealed", CreatedAt = Now,
    };

    private static Connection Installed(DateTimeOffset? suspendedAt = null) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), GitHubInstallationId = 7, Account = "Couchworks", AccountType = "Organization",
        AddedAt = Now, SuspendedAt = suspendedAt,
    };

    [Fact]
    public void The_GitHub_Apps_status_says_where_to_install_it_once_it_is_created()
    {
        var created = ConnectionRules.StatusOf(App, new Uri("https://github.com/"), Tunnel);
        var notYet = ConnectionRules.StatusOf(null, new Uri("https://github.com/"), Tunnel);

        Assert.Equal((true, "https://github.com/apps/sofa-couchworks/installations/new"), (created.Created, created.InstallUrl));
        Assert.Equal((false, null, "https://sofa.example.com/", true), (notYet.Created, notYet.InstallUrl, notYet.PublicAddress, notYet.GitHubCanReachPublicAddress));
    }

    [Fact]
    public void The_Apps_bot_is_its_slug_as_GitHub_names_its_pushes()
    {
        Assert.Equal("sofa-couchworks[bot]", ConnectionRules.BotOf(App).Login);
    }

    [Fact]
    public void A_Connection_gets_no_token_while_suspended_or_before_the_App_is_created()
    {
        Assert.Equal("The Connection's installation is suspended on GitHub.", ConnectionRules.ProblemIssuingATokenFor(Installed(Now), App));
        Assert.Equal(ConnectionRules.NoGitHubAppYet, ConnectionRules.ProblemIssuingATokenFor(Installed(), null));
        Assert.Null(ConnectionRules.ProblemIssuingATokenFor(Installed(), App));
    }

    [Fact]
    public void A_Connections_Repositories_read_in_order_of_their_names_whatever_their_case()
    {
        var repositories = ConnectionRules.RepositoriesOf(
            [new InstallationRepository("Couchworks/web", true), new InstallationRepository("couchworks/api", false)]);

        Assert.Equal(["couchworks/api", "Couchworks/web"], repositories.Select(repository => repository.FullName));
    }

    [Fact]
    public void An_installation_granting_everything_Sofa_asks_for_lacks_nothing()
    {
        Assert.Empty(ConnectionRules.MissingGrants(SofasGitHubGrants.Permissions, SofasGitHubGrants.Events));
    }

    [Fact]
    public void An_installation_from_before_Previews_lacks_Deployments_read_and_the_deployment_status_event()
    {
        var granted = SofasGitHubGrants.Permissions.Where(p => p.Key != "deployments").ToDictionary();
        var events = SofasGitHubGrants.Events.Where(e => e != "deployment_status").ToList();

        Assert.Equal(["Deployments: read", "the deployment_status event"], ConnectionRules.MissingGrants(granted, events));
    }

    [Fact]
    public void An_organisations_installation_lists_no_account_permission_such_as_email_addresses_and_lacks_none_for_it()
    {
        var granted = SofasGitHubGrants.Permissions.Where(p => p.Key != "emails").ToDictionary();

        Assert.Empty(ConnectionRules.MissingGrants(granted, SofasGitHubGrants.Events));
    }

    [Fact]
    public void A_permission_granted_only_to_read_where_Sofa_asks_to_write_is_missing_and_one_granted_to_write_where_it_reads_is_not()
    {
        var granted = new Dictionary<string, string>(SofasGitHubGrants.Permissions) { ["contents"] = "read", ["deployments"] = "write" };

        Assert.Equal(["Contents: write"], ConnectionRules.MissingGrants(granted, SofasGitHubGrants.Events));
    }
}
