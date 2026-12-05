using Microsoft.EntityFrameworkCore;
using Sofa.Code.Data;
using Sofa.Code.GitHub;
using Sofa.Contracts.Code;

namespace Sofa.Code.PullRequests;

public static class IssueClosingHandler
{
    public static async Task Handle(
        NameTheIssueToClose naming,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        ILogger<NameTheIssueToClose> logger,
        CancellationToken cancellation)
    {
        var kept = await db.PullRequests.AsNoTracking().SingleOrDefaultAsync(
            p => p.ProjectId == naming.ProjectId && p.Repository == naming.Repository && p.Number == naming.Number, cancellation);
        if (kept is null)
        {
            logger.LogWarning("Code knows no pull request {Repository}#{Number} of {Key} to name its issue in", naming.Repository, naming.Number, naming.WorkItemKey);
            return;
        }

        var token = await connections.ToOpenPullRequestsOfAsync(kept.ConnectionId, kept.Repository, cancellation);
        var read = await gitHub.PullRequestAsync(token, kept.Repository, kept.Number, cancellation);
        if (read is null || ClosingKeywords.BodyClosing(read.Body, kept.Repository, naming.Issue) is not { } body)
        {
            return;
        }

        await gitHub.UpdatePullRequestBodyAsync(token, kept.Repository, kept.Number, body, cancellation);
        logger.LogInformation("Code named {Issue} with a closing keyword in {Key}'s pull request {Repository}#{Number}",
            naming.Issue.Url, naming.WorkItemKey, kept.Repository, kept.Number);
    }
}
