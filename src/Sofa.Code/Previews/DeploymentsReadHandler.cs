using Microsoft.EntityFrameworkCore;
using Sofa.Code.Data;
using Sofa.Code.GitHub;
using Wolverine;

namespace Sofa.Code.Previews;

public static class DeploymentsReadHandler
{
    public const string Queue = "deployments-read";

    public static async Task<OutgoingMessages> Handle(
        ReadDeploymentsOfCommit read,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        ILogger<ReadDeploymentsOfCommit> logger,
        CancellationToken cancellation)
    {
        var pull = await db.PullRequests.SingleOrDefaultAsync(
            p => p.ProjectId == read.ProjectId && p.Repository == read.Repository && p.Number == read.Number, cancellation);
        var binding = await db.Bindings.SingleOrDefaultAsync(b => b.ProjectId == read.ProjectId, cancellation);
        if (pull is null || pull.HeadSha != read.Commit || !PreviewRules.Follows(pull) || binding?.PreviewEnvironment is not { } environment)
        {
            return [];
        }

        DeploymentStatusSeen? latest;
        try
        {
            latest = await LatestStatusAsync(read, environment, pull.ConnectionId, connections, gitHub, cancellation);
        }
        catch (InvalidOperationException refused)
        {
            logger.LogWarning(refused, "Code couldn't read the deployments of {Commit} in {Repository}", read.Commit, read.Repository);
            return [];
        }

        if (latest is null)
        {
            logger.LogInformation("GitHub has no deployment of {Commit} in {Repository} to {Environment} yet", read.Commit, read.Repository, environment);
            return [];
        }

        var previews = new CodesPreviews(db, logger);
        return await previews.KeepAsync(latest, cancellation) is { } status
            && previews.Tell(PreviewRules.EventFor(status, pull, environment), pull) is { } told
            ? [told]
            : [];
    }

    private static async Task<DeploymentStatusSeen?> LatestStatusAsync(
        ReadDeploymentsOfCommit read, string environment, Guid connectionId, ConnectionsTokens connections, GitHubRepositories gitHub,
        CancellationToken cancellation)
    {
        var token = await connections.ToReadDeploymentsOfAsync(connectionId, read.Repository, cancellation);
        DeploymentStatusSeen? latest = null;
        foreach (var deployment in await gitHub.DeploymentsAsync(token, read.Repository, read.Commit, environment, cancellation))
        {
            if (await gitHub.LatestStatusAsync(token, read.Repository, deployment.Id, cancellation) is { State: { } state } status
                && (latest is null || status.Id > latest.StatusId))
            {
                latest = DeploymentStatusSeen.Of(read.Repository, status.Environment ?? deployment.Environment ?? environment, read.Commit,
                    status.Id, state, status.EnvironmentUrl, status.LogUrl, status.TargetUrl, status.Description, status.CreatedAt);
            }
        }

        return latest;
    }
}
