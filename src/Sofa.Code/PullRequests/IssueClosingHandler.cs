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
        if (await PullRequestToEdit.ReadAsync(db, connections, gitHub, naming.ProjectId, naming.Repository, naming.Number, cancellation) is not { } editing)
        {
            logger.LogWarning("Code knows no pull request {Repository}#{Number} of {Key} to name its issue in", naming.Repository, naming.Number, naming.WorkItemKey);
            return;
        }

        var (kept, token, read) = editing;
        if (read is null || ClosingKeywords.BodyClosing(read.Body, kept.Repository, naming.Issue) is not { } body)
        {
            return;
        }

        await gitHub.UpdatePullRequestBodyAsync(token, kept.Repository, kept.Number, body, cancellation);
        logger.LogInformation("Code named {Issue} with a closing keyword in {Key}'s pull request {Repository}#{Number}",
            naming.Issue.Url, naming.WorkItemKey, kept.Repository, kept.Number);
    }

    public static async Task Handle(
        KeepTheIssueOpenOnMerge keeping,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        ILogger<KeepTheIssueOpenOnMerge> logger,
        CancellationToken cancellation)
    {
        if (await PullRequestToEdit.ReadAsync(db, connections, gitHub, keeping.ProjectId, keeping.Repository, keeping.Number, cancellation) is not { } editing)
        {
            logger.LogWarning("Code knows no pull request {Repository}#{Number} of {Key} to keep its issue open in", keeping.Repository, keeping.Number,
                keeping.WorkItemKey);
            return;
        }

        var (kept, token, read) = editing;
        if (read is null || ClosingKeywords.BodyKeepingOpen(read.Body, kept.Repository, keeping.Issue) is not { } body)
        {
            return;
        }

        await gitHub.UpdatePullRequestBodyAsync(token, kept.Repository, kept.Number, body, cancellation);
        logger.LogInformation("Code took the closing keyword naming {Issue} out of {Key}'s pull request {Repository}#{Number}, as its Request has a follow-up",
            keeping.Issue.Url, keeping.WorkItemKey, kept.Repository, kept.Number);
    }
}
