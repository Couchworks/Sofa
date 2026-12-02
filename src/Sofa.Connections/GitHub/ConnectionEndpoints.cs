using Microsoft.EntityFrameworkCore;
using Sofa.Connections.Data;
using Sofa.Contracts.Connections;

namespace Sofa.Connections.GitHub;

public static class ConnectionEndpoints
{
    public static IEndpointRouteBuilder MapConnections(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/github-app", GitHubAppStatus);
        endpoints.MapGet("/github-app/bot", GitHubAppBot);
        endpoints.MapGet("/workspaces/{workspaceId:guid}/connections", ConnectionsOf);
        endpoints.MapGet("/workspaces/{workspaceId:guid}/connections/{connectionId:guid}/repositories", RepositoriesOf);
        endpoints.MapPost("/connections/{connectionId:guid}/installation-tokens", IssueInstallationToken);
        return endpoints;
    }

    private static async Task<IResult> RepositoriesOf(
        Guid workspaceId,
        Guid connectionId,
        ConnectionsDb db,
        GitHubAppAccess access,
        GitHubApi gitHub,
        CancellationToken cancellation)
    {
        var connection = await db.Connections.SingleOrDefaultAsync(
            c => c.Id == connectionId && c.WorkspaceId == workspaceId, cancellation);
        if (connection is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such Connection.");
        }

        var (token, problem) = await InstallationTokenFor(connection, new InstallationTokenAsked(), access, gitHub, cancellation);
        if (token is null)
        {
            return problem!;
        }

        return Results.Ok(ConnectionRules.RepositoriesOf(await gitHub.InstallationRepositories(token.Token, cancellation)));
    }

    private static async Task<GitHubAppStatus> GitHubAppStatus(
        GitHubAppAccess access,
        PublicAddress publicAddress,
        Microsoft.Extensions.Options.IOptions<GitHubOptions> github,
        CancellationToken cancellation) =>
        ConnectionRules.StatusOf(await access.FindApp(cancellation), github.Value.WebAddress, publicAddress);

    private static async Task<IResult> GitHubAppBot(GitHubAppAccess access, CancellationToken cancellation) =>
        await access.FindApp(cancellation) is { } app
            ? Results.Ok(ConnectionRules.BotOf(app))
            : Results.Problem(statusCode: StatusCodes.Status404NotFound, title: ConnectionRules.NoGitHubAppYet);

    private static async Task<List<ConnectionSummary>> ConnectionsOf(
        Guid workspaceId, ConnectionsDb db, CancellationToken cancellation) =>
        await db.Connections
            .Where(c => c.WorkspaceId == workspaceId)
            .OrderBy(c => c.AddedAt)
            .Select(c => new ConnectionSummary(c.Id, c.System, c.Account, c.AccountType, c.AddedAt, c.SuspendedAt != null))
            .ToListAsync(cancellation);

    private static async Task<IResult> IssueInstallationToken(
        Guid connectionId,
        InstallationTokenAsked? scope,
        ConnectionsDb db,
        GitHubAppAccess access,
        GitHubApi gitHub,
        CancellationToken cancellation)
    {
        var connection = await db.Connections.FindAsync([connectionId], cancellation);
        if (connection is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "No such Connection.");
        }

        var (token, problem) = await InstallationTokenFor(connection, scope ?? new(), access, gitHub, cancellation);
        return token is null ? problem! : Results.Ok(token);
    }

    private static async Task<(InstallationToken? Token, IResult? Problem)> InstallationTokenFor(
        Connection connection,
        InstallationTokenAsked scope,
        GitHubAppAccess access,
        GitHubApi gitHub,
        CancellationToken cancellation)
    {
        var app = await access.FindApp(cancellation);
        if (ConnectionRules.ProblemIssuingATokenFor(connection, app) is { } problem)
        {
            return (null, Results.Problem(statusCode: StatusCodes.Status409Conflict, title: problem));
        }

        var created = await gitHub.CreateInstallationToken(
            await access.AppJwt(app!, cancellation), connection.GitHubInstallationId, scope, cancellation);
        return (new InstallationToken(created.Token, created.ExpiresAt), null);
    }
}
