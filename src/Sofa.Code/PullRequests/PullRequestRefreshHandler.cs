using Microsoft.EntityFrameworkCore;
using Sofa.Code.Data;
using Sofa.Code.GitHub;
using Wolverine;

namespace Sofa.Code.PullRequests;

public static class PullRequestRefreshHandler
{
    public const string Queue = "pull-request-refreshes";

    public static async Task<OutgoingMessages> Handle(
        RefreshPullRequestsOfWorkItem refresh,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        TimeProvider time,
        ILogger<RefreshPullRequestsOfWorkItem> logger,
        CancellationToken cancellation)
    {
        var binding = await db.Bindings.SingleOrDefaultAsync(b => b.ProjectId == refresh.ProjectId, cancellation);
        if (binding is null)
        {
            return [];
        }

        var kept = await db.PullRequests
            .Where(p => p.ProjectId == refresh.ProjectId && p.WorkItemKey == refresh.WorkItemKey)
            .ToListAsync(cancellation);
        var changes = new OutgoingMessages();
        foreach (var pull in kept)
        {
            try
            {
                var token = await connections.ToReadPullRequestsOfAsync(pull.ConnectionId, pull.Repository, cancellation);
                if (await gitHub.PullRequestAsync(token, pull.Repository, pull.Number, cancellation) is { } read
                    && await PullRequestTracking.SeeAsync(
                        db, binding, pull.Repository, pull.Number, PullRequestRules.Seen(read, time.GetUtcNow()), cancellation) is { } change)
                {
                    changes.Add(change);
                }
            }
            catch (Exception unread) when (unread is HttpRequestException or InvalidOperationException)
            {
                logger.LogWarning(unread, "Code couldn't read pull request {Repository}#{Number} on GitHub, so it keeps what it had",
                    pull.Repository, pull.Number);
            }
        }

        return changes;
    }
}
