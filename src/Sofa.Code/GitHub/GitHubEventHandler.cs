using Microsoft.EntityFrameworkCore;
using Sofa.Code.Bindings;
using Sofa.Code.Data;
using Sofa.Code.MergeQueue;
using Sofa.Code.Previews;
using Sofa.Code.Publishes;
using Sofa.Code.PullRequests;
using Sofa.Code.Pushes;
using Sofa.Contracts.Code;
using Sofa.Contracts.Connections;
using Wolverine;

namespace Sofa.Code.GitHub;

public static class GitHubEventHandler
{
    public const string PushesAwaitingAMerge = "pushes-awaiting-a-merge";

    public const string PushesPutBack = "pushes-put-back";

    public static async Task<OutgoingMessages> Handle(
        JudgeThePushAgain again,
        CodeDb db,
        SofasGitHubApp app,
        TimeProvider time,
        ILogger<JudgeThePushAgain> logger,
        CancellationToken cancellation) =>
        await new CodesMergeQueue(db, time, logger).JudgeAsync(
            again.Pushed, await app.BotAsync(cancellation), again.WorkspaceId, again.ConnectionId, again.Asked, cancellation);

    public static async Task<OutgoingMessages> Handle(
        GitHubEventReceived received,
        CodeDb db,
        SofasGitHubApp app,
        TimeProvider time,
        ILogger<GitHubEventReceived> logger,
        CancellationToken cancellation)
    {
        if (received is not { ConnectionId: { } connectionId, WorkspaceId: { } workspaceId })
        {
            return [];
        }

        return received.Event switch
        {
            GitHubPayloads.PullRequest when GitHubPayloads.ReadPullRequest(received.Payload, time.GetUtcNow()) is { } changed =>
                await PullRequestChangedAsync(changed, workspaceId, connectionId, db, time, logger, cancellation),
            GitHubPayloads.Push when GitHubPayloads.ReadPush(received.Payload) is { } pushed =>
                await PushedAsync(pushed, workspaceId, connectionId, db, app, time, logger, cancellation),
            GitHubPayloads.DeploymentStatus when GitHubPayloads.ReadDeploymentStatus(received.Payload) is { } seen =>
                [.. await new CodesPreviews(db, logger).HearAsync(seen, workspaceId, connectionId, cancellation)],
            _ => [],
        };
    }

    private static async Task<OutgoingMessages> PullRequestChangedAsync(
        PullRequestChanged changed,
        Guid workspaceId,
        Guid connectionId,
        CodeDb db,
        TimeProvider time,
        ILogger logger,
        CancellationToken cancellation)
    {
        var outgoing = new OutgoingMessages();
        var mayNowMergeOrNot = changed.Open && changed.Action is "opened" or "reopened" or "synchronize";
        var previews = new CodesPreviews(db, logger);
        var seen = new SeenPullRequest(changed.Title, changed.Url, changed.HeadBranch, changed.BaseBranch, changed.DefaultBranch,
            PullRequestRules.StateOf(changed.Open, changed.Merged), changed.At, changed.HeadSha, changed.MergedBy);
        foreach (var binding in await KeptBindings.HoldingAsync(db, workspaceId, connectionId, changed.Repository, cancellation))
        {
            if (await PullRequestTracking.SeeAsync(db, binding, changed.Repository, changed.Number, seen, cancellation) is { } codesEvent)
            {
                outgoing.Add((object)codesEvent);
                logger.LogInformation("Code sent {Event} for {WorkItemKey}: pull request {Repository}#{Number}",
                    codesEvent.GetType().Name, codesEvent.PullRequest.WorkItemKey, changed.Repository, changed.Number);
            }

            foreach (var kept in db.PullRequests.Local.Where(p => p.ProjectId == binding.ProjectId && p.Repository == changed.Repository && p.Number == changed.Number))
            {
                if (mayNowMergeOrNot && PreviewRules.HeadSeen(kept) is { } headSeen)
                {
                    outgoing.Add(headSeen);
                }

                outgoing.AddRange(await previews.HeadSeenAsync(kept, binding, cancellation));
            }
        }

        if (mayNowMergeOrNot)
        {
            foreach (var kept in db.PullRequests.Local.Where(p => p.Repository == changed.Repository && p.Number == changed.Number))
            {
                outgoing.Add(CheckWhetherItMerges.First(kept));
            }
        }

        outgoing.AddRange(await new CodesMergeQueue(db, time, logger).HearAsync(changed, cancellation));
        outgoing.AddRange(await new CodesPublishes(db, time, logger).HearAsync(changed, cancellation));
        return outgoing;
    }

    private static async Task<OutgoingMessages> PushedAsync(
        Pushed pushed,
        Guid workspaceId,
        Guid connectionId,
        CodeDb db,
        SofasGitHubApp app,
        TimeProvider time,
        ILogger logger,
        CancellationToken cancellation)
    {
        var checks = pushed.Branch is not null
            ? await PullRequestsIntoAsync(db, workspaceId, connectionId, pushed, cancellation)
            : [];
        var judged = await new CodesMergeQueue(db, time, logger).JudgeAsync(
            pushed, await app.BotAsync(cancellation), workspaceId, connectionId, 0, cancellation);
        return [.. checks, .. judged];
    }

    private static async Task<List<object>> PullRequestsIntoAsync(
        CodeDb db, Guid workspaceId, Guid connectionId, Pushed pushed, CancellationToken cancellation)
    {
        var projects = (await KeptBindings.HoldingAsync(db, workspaceId, connectionId, pushed.Repository, cancellation)).Select(b => b.ProjectId).ToList();
        var open = await db.PullRequests
            .Where(p => projects.Contains(p.ProjectId) && p.Repository == pushed.Repository && p.State == PullRequestState.Open && p.BaseBranch == pushed.Branch)
            .ToListAsync(cancellation);
        return open.Select(CheckWhetherItMerges.First).ToList();
    }

    public static async Task<OutgoingMessages> Handle(
        PutThePushBack putting,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        ILogger<PutThePushBack> logger,
        CancellationToken cancellation)
    {
        var pushed = putting.Pushed;
        var undone = await PutBackAsync(putting, connections, gitHub, logger, cancellation);
        if (!undone && await db.PushesByCode.FindAsync([putting.UndoingId], cancellation) is { } undoing)
        {
            db.PushesByCode.Remove(undoing);
        }

        logger.LogWarning("Code caught a push outside its Sandbox: {Why} {Undone}", putting.Why,
            undone ? "Code put it back." : "Code couldn't put it back.");
        return
        [
            new PushOutsideItsSandboxCaught(putting.WorkspaceId, putting.ProjectId, pushed.Repository, pushed.Ref, pushed.Before, pushed.After,
                undone, putting.RunsThatCouldHavePushed, putting.Why),
        ];
    }

    private static async Task<bool> PutBackAsync(
        PutThePushBack putting,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        ILogger logger,
        CancellationToken cancellation)
    {
        var pushed = putting.Pushed;
        try
        {
            var token = await connections.ToChangeRefsOfAsync(putting.ConnectionId, pushed.Repository, cancellation);
            var undoing = PushRules.UndoingOf(pushed) switch
            {
                Undoing.DeleteTheRef => gitHub.DeleteRefAsync(token, pushed.Repository, pushed.Ref, cancellation),
                Undoing.CreateTheRefAgain => gitHub.CreateRefAsync(token, pushed.Repository, pushed.Ref, pushed.Before, cancellation),
                _ => gitHub.PutRefBackAsync(token, pushed.Repository, pushed.Ref, pushed.Before, cancellation),
            };
            await undoing;
            return true;
        }
        catch (Exception failed) when (failed is HttpRequestException or InvalidOperationException)
        {
            logger.LogError(failed, "Code couldn't undo the push to {Ref} in {Repository}", pushed.Ref, pushed.Repository);
            return false;
        }
    }
}
