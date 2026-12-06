using Sofa.Code.Data;
using Sofa.Code.GitHub;
using Sofa.Code.MergeQueue;
using Sofa.Code.Pushes;
using Sofa.Contracts.Code;
using Wolverine;

namespace Sofa.Code.Publishes;

public static class PublishHandler
{
    public const string Queue = "publishes";

    public static async Task<OutgoingMessages> Handle(
        PublishKnowledge publishing,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        TimeProvider time,
        ILogger<PublishKnowledge> logger,
        CancellationToken cancellation)
    {
        if (await db.Publishes.FindAsync([publishing.PublishId], cancellation) is not null)
        {
            return [];
        }

        var token = await connections.ToChangeRefsOfAsync(publishing.ConnectionId, publishing.Repository, cancellation);
        var baseTree = await gitHub.TreeOfCommitAsync(token, publishing.Repository, publishing.FromHead, cancellation);
        var tree = await gitHub.CreateTreeAsync(token, publishing.Repository, baseTree, publishing.Files, cancellation);
        var commit = await gitHub.CreateCommitAsync(token, publishing.Repository, publishing.Title, tree, publishing.FromHead, cancellation);
        var now = time.GetUtcNow();
        var publish = KeptPublish.Of(publishing, commit, now);
        db.Publishes.Add(publish);
        db.PushesByCode.Add(PushByCode.Leaving(publish.Repository, PushRules.Branches + publish.Branch, commit, CodesPush.Publish, now));
        logger.LogInformation("Code committed {Key}'s Publish {PublishId} to {Repository} as {Commit} on {Head}: {Files}",
            publish.WorkItemKey, publish.Id, publish.Repository, commit, publish.FromHead, string.Join(", ", publishing.Files.Select(f => f.Path)));
        return [new OpenThePublish(publish.Id)];
    }

    public static async Task<OutgoingMessages> Handle(
        OpenThePublish opening,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        TimeProvider time,
        ILogger<OpenThePublish> logger,
        CancellationToken cancellation)
    {
        if (await db.Publishes.FindAsync([opening.PublishId], cancellation) is not { State: PublishState.Committed } publish)
        {
            return [];
        }

        var refs = await connections.ToChangeRefsOfAsync(publish.ConnectionId, publish.Repository, cancellation);
        if (await gitHub.HeadOfBranchAsync(refs, publish.Repository, publish.Branch, cancellation) is null)
        {
            await gitHub.CreateRefAsync(refs, publish.Repository, PushRules.Branches + publish.Branch, publish.Commit, cancellation);
        }

        var pullRequests = await connections.ToOpenPullRequestsOfAsync(publish.ConnectionId, publish.Repository, cancellation);
        var mainBranch = await gitHub.DefaultBranchAsync(pullRequests, publish.Repository, cancellation);
        var opened = await gitHub.OpenPullRequestAsync(pullRequests, publish.Repository, publish.Title, publish.Branch, mainBranch, publish.Body, cancellation);
        publish.Opened(opened.Number, opened.HtmlUrl ?? "");
        db.MergeQueue.Add(publish.ToMerge(mainBranch, time.GetUtcNow()));
        logger.LogInformation("Code opened {Key}'s Publish {PublishId} as {Url} and queued it to merge into {Main}",
            publish.WorkItemKey, publish.Id, publish.Url, mainBranch);
        return [publish.OpenedAnswer, new MergeNextInto(publish.Repository, mainBranch)];
    }

    public static async Task Handle(
        WithdrawThePublish withdrawing,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        ILogger<WithdrawThePublish> logger,
        CancellationToken cancellation)
    {
        if (await db.Publishes.FindAsync([withdrawing.PublishId], cancellation) is not { State: PublishState.Withdrawn } publish)
        {
            return;
        }

        if (publish.Number is { } number)
        {
            var pullRequests = await connections.ToOpenPullRequestsOfAsync(publish.ConnectionId, publish.Repository, cancellation);
            await gitHub.ClosePullRequestAsync(pullRequests, publish.Repository, number, cancellation);
        }

        var refs = await connections.ToChangeRefsOfAsync(publish.ConnectionId, publish.Repository, cancellation);
        await gitHub.DeleteRefAsync(refs, publish.Repository, PushRules.Branches + publish.Branch, cancellation);
        logger.LogInformation("Code closed {Key}'s withdrawn Publish {PublishId}, {Url}, and deleted its branch {Branch}",
            publish.WorkItemKey, publish.Id, publish.Url, publish.Branch);
    }
}
