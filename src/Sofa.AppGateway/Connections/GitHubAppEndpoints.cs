using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Sofa.AppGateway.Access;
using Sofa.AppGateway.GitHubReturns;
using Sofa.Contracts.Connections;
using Wolverine;

namespace Sofa.AppGateway.Connections;

public static class GitHubAppEndpoints
{
    public static readonly TimeSpan ConnectionsAnswersWithin = TimeSpan.FromSeconds(30);

    public const string GitHubAppQuery = "github-app";
    public const string ConnectionQuery = "connection";
    public static RouteGroupBuilder MapGitHubAppApi(this RouteGroupBuilder workspace)
    {
        workspace.MapGet("/github-app", (ConnectionsClient connections, CancellationToken cancellation) =>
                connections.GitHubApp(cancellation))
            .WithName("GetGitHubApp")
            .WithSummary("Whether Sofa's GitHub App has been created.");

        workspace.MapPost("/github-app/creations", StartCreation)
            .WithName("StartGitHubAppCreation")
            .WithSummary("The form that sends the GitHub App's manifest to GitHub, to create the App there.")
            .ProducesProblem(StatusCodes.Status409Conflict);

        workspace.MapPost("/github-app/installations", StartInstallation)
            .WithName("StartGitHubAppInstallation")
            .WithSummary("Where to send the browser to install Sofa's GitHub App on an organisation or account.")
            .ProducesProblem(StatusCodes.Status409Conflict);

        workspace.MapGet("/connections", (SignedInAdmin admin, ConnectionsClient connections, CancellationToken cancellation) =>
                connections.ConnectionsOf(admin.WorkspaceId, cancellation))
            .WithName("GetConnections")
            .WithSummary("The Workspace's Connections to outside systems.");

        workspace.MapGet("/connections/{connectionId:guid}/repositories", RepositoriesOf)
            .WithName("GetConnectionRepositories")
            .WithSummary("The Repositories a Connection reaches, to bind a Project to.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return workspace;
    }

    private static async Task<Results<Ok<List<ConnectionRepository>>, ProblemHttpResult>> RepositoriesOf(
        Guid connectionId, SignedInAdmin admin, ConnectionsClient connections, CancellationToken cancellation)
    {
        var answer = await connections.RepositoriesOf(admin.WorkspaceId, connectionId, cancellation);
        return answer.Value is { } repositories
            ? TypedResults.Ok(repositories)
            : TypedResults.Problem(statusCode: answer.Status, title: answer.Problem);
    }

    public static RouteGroupBuilder MapGitHubAppReturns(this RouteGroupBuilder returns)
    {
        returns.MapGet(GitHubAppPaths.Created, FinishCreation)
            .WithMetadata(new GitHubReturnPlace(GitHubReturnTo.Created, GitHubAppQuery));
        returns.MapGet(GitHubAppPaths.Installed, AddInstallation)
            .WithMetadata(new GitHubReturnPlace(GitHubReturnTo.Installed, ConnectionQuery));
        return returns;
    }

    private static async Task<Results<Ok<GitHubAppCreationForm>, ProblemHttpResult>> StartCreation(
        NewGitHubApp app,
        SignedInAdmin admin,
        GitHubReturnStates states,
        HttpContext http,
        IMessageBus bus,
        CancellationToken cancellation)
    {
        var (state, started) = states.Mint(GitHubReturnTo.Created, admin);
        var answer = await bus.InvokeAsync<GitHubAppManifestAnswer>(
            new StartGitHubAppCreation(admin.WorkspaceId, app.Organisation, app.Name, state), cancellation, ConnectionsAnswersWithin);
        if (answer is not { FormAction: { } formAction, Manifest: { } manifest })
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: answer.Problem);
        }

        GitHubReturnCookie.Remember(http, started, states.Lifetime);
        return TypedResults.Ok(new GitHubAppCreationForm(formAction, manifest));
    }

    private static async Task<Results<Ok<GitHubAppInstallation>, ProblemHttpResult>> StartInstallation(
        SignedInAdmin admin,
        GitHubReturnStates states,
        ConnectionsClient connections,
        HttpContext http,
        CancellationToken cancellation)
    {
        var app = await connections.GitHubApp(cancellation);
        if (app.InstallUrl is not { } installUrl)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: "Sofa's GitHub App hasn't been created yet.");
        }

        var (state, started) = states.Mint(GitHubReturnTo.Installed, admin);
        GitHubReturnCookie.Remember(http, started, states.Lifetime);
        return TypedResults.Ok(new GitHubAppInstallation($"{installUrl}?state={Uri.EscapeDataString(state)}"));
    }

    private static async Task<IResult> FinishCreation(
        string? code, StartedGitHubReturn started, IMessageBus bus, CancellationToken cancellation)
    {
        if (code is null)
        {
            return GitHubReturnAccess.BackToTheWebClient(GitHubAppQuery, "GitHub came back without the new App's code.");
        }

        var finished = await bus.InvokeAsync<GitHubAppCreationAnswer>(
            new FinishGitHubAppCreation(code, started.Return), cancellation, ConnectionsAnswersWithin);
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
            new AddGitHubInstallation(installationId.Value, started.Return), cancellation, ConnectionsAnswersWithin);
        return GitHubReturnAccess.BackToTheWebClient(ConnectionQuery, added.Problem);
    }
}

public sealed record NewGitHubApp(string? Organisation, string? Name);

public sealed record GitHubAppCreationForm(string FormAction, string Manifest);

public sealed record GitHubAppInstallation(string InstallUrl);
