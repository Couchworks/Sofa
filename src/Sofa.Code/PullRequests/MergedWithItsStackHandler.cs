using Sofa.Code.Data;
using Sofa.Code.GitHub;
using Sofa.Contracts.Code;

namespace Sofa.Code.PullRequests;

public static class MergedWithItsStackHandler
{
    public static async Task Handle(
        ClosePullRequestMergedWith closing,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        ILogger<ClosePullRequestMergedWith> logger,
        CancellationToken cancellation)
    {
        if (await PullRequestToEdit.ReadAsync(db, connections, gitHub, closing.ProjectId, closing.Repository, closing.Number, cancellation) is not { } editing)
        {
            logger.LogWarning("Code knows no pull request {Repository}#{Number} of {Key} to close", closing.Repository, closing.Number, closing.WorkItemKey);
            return;
        }

        var (kept, token, read) = editing;
        if (read is null || read.Merged || read.State == "closed")
        {
            logger.LogInformation("Code left {Key}'s pull request {Repository}#{Number} as GitHub shows it: {State}", closing.WorkItemKey, kept.Repository,
                kept.Number, read is null ? "gone" : read.Merged ? "merged" : "closed");
            return;
        }

        await gitHub.CommentOnPullRequestAsync(token, kept.Repository, kept.Number,
            MergedWithItsStack.Comment(closing.WorkItemKey, closing.MergedWithKey, closing.MergedWithUrl), cancellation);
        await gitHub.ClosePullRequestAsync(token, kept.Repository, kept.Number, cancellation);
        logger.LogInformation("Code closed {Key}'s pull request {Repository}#{Number}, merged with {Upper}'s {Url}", closing.WorkItemKey, kept.Repository,
            kept.Number, closing.MergedWithKey, closing.MergedWithUrl);
    }
}
