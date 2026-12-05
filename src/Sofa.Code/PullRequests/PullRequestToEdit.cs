using Microsoft.EntityFrameworkCore;
using Sofa.Code.Data;
using Sofa.Code.GitHub;

namespace Sofa.Code.PullRequests;

public sealed record PullRequestToEdit(KeptPullRequest Kept, string Token, PullRequestOnGitHub? OnGitHub)
{
    public static async Task<PullRequestToEdit?> ReadAsync(
        CodeDb db, ConnectionsTokens connections, GitHubRepositories gitHub, Guid projectId, string repository, long number, CancellationToken cancellation)
    {
        var kept = await db.PullRequests.AsNoTracking().SingleOrDefaultAsync(
            p => p.ProjectId == projectId && p.Repository == repository && p.Number == number, cancellation);
        if (kept is null)
        {
            return null;
        }

        var token = await connections.ToOpenPullRequestsOfAsync(kept.ConnectionId, kept.Repository, cancellation);
        return new PullRequestToEdit(kept, token, await gitHub.PullRequestAsync(token, kept.Repository, kept.Number, cancellation));
    }
}
