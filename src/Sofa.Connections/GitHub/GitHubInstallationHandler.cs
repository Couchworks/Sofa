using Microsoft.EntityFrameworkCore;
using Sofa.Connections.Persistence;
using Sofa.Contracts.Connections;

namespace Sofa.Connections.GitHub;

public static class GitHubInstallationHandler
{
    public static async Task<GitHubInstallationAnswer> Handle(
        AddGitHubInstallation command,
        ConnectionsDb db,
        GitHubAppAccess access,
        GitHubApi gitHub,
        TimeProvider time,
        ILogger<AddGitHubInstallation> logger,
        CancellationToken cancellation)
    {
        if (!await GitHubReturns.UseOnce(command.StartedBy, db, time, cancellation))
        {
            return new GitHubInstallationAnswer(null, GitHubReturns.AlreadyUsed);
        }

        var workspaceId = command.StartedBy.WorkspaceId;
        var app = await access.FindApp(cancellation);
        if (app is null)
        {
            return new GitHubInstallationAnswer(null, "Sofa's GitHub App hasn't been created yet.");
        }

        GitHubInstallation installation;
        try
        {
            installation = await gitHub.Installation(await access.AppJwt(app, cancellation), command.InstallationId, cancellation);
        }
        catch (GitHubRefused refused)
        {
            logger.LogWarning(refused, "GitHub doesn't know installation {InstallationId} of the App", command.InstallationId);
            return new GitHubInstallationAnswer(null, "GitHub doesn't know that installation of Sofa's App.");
        }

        var connection = await db.Connections.SingleOrDefaultAsync(
            c => c.GitHubInstallationId == installation.Id, cancellation);
        if (connection is not null && connection.WorkspaceId != workspaceId)
        {
            return new GitHubInstallationAnswer(null, "That installation is already a Connection of another Workspace.");
        }

        if (connection is null)
        {
            connection = new Connection
            {
                Id = Guid.CreateVersion7(),
                WorkspaceId = workspaceId,
                GitHubInstallationId = installation.Id,
                Account = installation.Account.Login,
                AccountType = installation.Account.Type,
                AddedAt = time.GetUtcNow(),
            };
            db.Connections.Add(connection);
            logger.LogInformation(
                "Installation {InstallationId} on {Account} is now Connection {ConnectionId} of Workspace {WorkspaceId}",
                installation.Id, installation.Account.Login, connection.Id, workspaceId);
        }

        connection.Account = installation.Account.Login;
        connection.AccountType = installation.Account.Type;
        connection.SuspendedAt = installation.SuspendedAt;
        await db.SaveChangesAsync(cancellation);

        return new GitHubInstallationAnswer(connection.Id, Problem: null);
    }
}
