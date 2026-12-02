using Microsoft.AspNetCore.Mvc;
using Sofa.AppGateway.Access;
using Sofa.AppGateway.GitHubReturns;
using Sofa.Contracts.Connections;
using Wolverine;

namespace Sofa.AppGateway.Connections;

public static class GitHubAppReturnEndpoints
{
    public const string GitHubAppQuery = "github-app";
    public const string ConnectionQuery = "connection";

    public static RouteGroupBuilder MapGitHubAppReturns(this RouteGroupBuilder returns)
    {
        returns.MapGet(GitHubAppPaths.Created, FinishCreation)
            .WithMetadata(new GitHubReturnPlace(GitHubReturnTo.Created, GitHubAppQuery));
        returns.MapGet(GitHubAppPaths.Installed, AddInstallation)
            .WithMetadata(new GitHubReturnPlace(GitHubReturnTo.Installed, ConnectionQuery));
        return returns;
    }

    private static async Task<IResult> FinishCreation(
        string? code, StartedGitHubReturn started, IMessageBus bus, CancellationToken cancellation)
    {
        if (code is null)
        {
            return GitHubReturnAccess.BackToTheWebClient(GitHubAppQuery, "GitHub came back without the new App's code.");
        }

        var finished = await bus.InvokeAsync<GitHubAppCreationAnswer>(
            new FinishGitHubAppCreation(code, started.Return), cancellation, ConnectionsClient.AnswersWithin);
        return GitHubReturnAccess.BackToTheWebClient(GitHubAppQuery, finished.Problem);
    }

    private static async Task<IResult> AddInstallation(
        [FromQuery(Name = "installation_id")] long? installationId,
        StartedGitHubReturn started,
        IMessageBus bus,
        CancellationToken cancellation)
    {
        if (installationId is null)
        {
            return GitHubReturnAccess.BackToTheWebClient(ConnectionQuery,
                "GitHub came back without an installation; an organisation's owner may still need to approve it.");
        }

        var added = await bus.InvokeAsync<GitHubInstallationAnswer>(
            new AddGitHubInstallation(installationId.Value, started.Return), cancellation, ConnectionsClient.AnswersWithin);
        return GitHubReturnAccess.BackToTheWebClient(ConnectionQuery, added.Problem);
    }
}
