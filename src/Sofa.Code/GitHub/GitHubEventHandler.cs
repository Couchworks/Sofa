using Microsoft.EntityFrameworkCore;
using Sofa.Code.Bindings;
using Sofa.Code.Data;
using Sofa.Code.MergeQueue;
using Sofa.Code.PullRequests;
using Sofa.Code.Pushes;
using Sofa.Contracts.Code;
using Sofa.Contracts.Connections;
using Wolverine;

namespace Sofa.Code.GitHub;

public sealed record JudgeThePushAgain(Guid WorkspaceId, Guid ConnectionId, Pushed Pushed, int Asked);

public static class GitHubEventHandler
{
    public const string PushesAwaitingAMerge = "pushes-awaiting-a-merge";

    public static Task<OutgoingMessages> Handle(
        JudgeThePushAgain again,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        SofasGitHubApp app,
        TimeProvider time,
        ILogger<JudgeThePushAgain> logger,
        CancellationToken cancellation) =>
        JudgeAsync(again.Pushed, again.WorkspaceId, again.ConnectionId, db, connections, gitHub, app, time, logger, cancellation, again.Asked);

    public static async Task<OutgoingMessages> Handle(
        GitHubEventReceived received,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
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
                await PullRequestChangedAsync(changed, workspaceId, connectionId, db, connections, gitHub, time, logger, cancellation),
            GitHubPayloads.Push when GitHubPayloads.ReadPush(received.Payload) is { } pushed =>
                await PushedAsync(pushed, workspaceId, connectionId, db, connections, gitHub, app, time, logger, cancellation),
            _ => [],
        };
    }

    private static async Task<OutgoingMessages> PullRequestChangedAsync(
        PullRequestChanged changed,
        Guid workspaceId,
        Guid connectionId,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        TimeProvider time,
        ILogger logger,
        CancellationToken cancellation)
    {
        var outgoing = new OutgoingMessages();
        var mayNowMergeOrNot = changed.Open && changed.Action is "opened" or "reopened" or "synchronize";
        var seen = new SeenPullRequest(changed.Title, changed.Url, changed.HeadBranch, changed.BaseBranch, changed.DefaultBranch,
            PullRequestRules.StateOf(changed.Open, changed.Merged), changed.At, changed.HeadSha);
        foreach (var binding in await BindingsHoldingAsync(db, workspaceId, connectionId, changed.Repository, cancellation))
        {
            if (await PullRequestTracking.SeeAsync(db, binding, changed.Repository, changed.Number, seen, cancellation) is { } codesEvent)
            {
                outgoing.Add((object)codesEvent);
                logger.LogInformation("Code sent {Event} for {WorkItemKey}: pull request {Repository}#{Number}",
                    codesEvent.GetType().Name, codesEvent.PullRequest.WorkItemKey, changed.Repository, changed.Number);
            }
        }

        await db.SaveChangesAsync(cancellation);
        if (mayNowMergeOrNot)
        {
            foreach (var kept in await db.PullRequests.Where(p => p.Repository == changed.Repository && p.Number == changed.Number).ToListAsync(cancellation))
            {
                outgoing.Add(WhetherItMergesHandler.First(kept));
            }
        }

        outgoing.AddRange(await TheQueueHearsAsync(changed, db, connections, gitHub, time, logger, cancellation));
        return outgoing;
    }

    private static async Task<OutgoingMessages> TheQueueHearsAsync(
        PullRequestChanged changed,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        TimeProvider time,
        ILogger logger,
        CancellationToken cancellation)
    {
        var outgoing = new OutgoingMessages();
        foreach (var queued in await db.MergeQueue.Where(q => q.Repository == changed.Repository && q.Number == changed.Number).ToListAsync(cancellation))
        {
            if (changed.Merged)
            {
                outgoing.AddRange(await MergeQueueHandler.ConcludeAsync(queued, MergeOutcome.Merged, null, "", changed.MergeCommitSha,
                    db, connections, gitHub, time, logger, cancellation));
            }
            else if (!changed.Open)
            {
                outgoing.AddRange(await MergeQueueHandler.ConcludeAsync(queued, MergeOutcome.NotMerged, null, "It was closed.", null,
                    db, connections, gitHub, time, logger, cancellation));
            }
            else if (changed.HeadSha is { } head && queued.ExpectedHead is { } expected && head != expected)
            {
                outgoing.AddRange(await MergeQueueHandler.ConcludeAsync(queued, MergeOutcome.HeadMoved, null,
                    $"Its head moved from {expected[..Math.Min(7, expected.Length)]} to {head[..Math.Min(7, head.Length)]} after its Review.", null,
                    db, connections, gitHub, time, logger, cancellation));
            }
        }

        return outgoing;
    }

    private static async Task<OutgoingMessages> PushedAsync(
        Pushed pushed,
        Guid workspaceId,
        Guid connectionId,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        SofasGitHubApp app,
        TimeProvider time,
        ILogger logger,
        CancellationToken cancellation)
    {
        var checks = pushed.Branch is not null
            ? await PullRequestsIntoAsync(db, workspaceId, connectionId, pushed, cancellation)
            : [];
        var judged = await JudgeAsync(pushed, workspaceId, connectionId, db, connections, gitHub, app, time, logger, cancellation);
        return [.. checks, .. judged];
    }

    private static async Task<List<object>> PullRequestsIntoAsync(
        CodeDb db, Guid workspaceId, Guid connectionId, Pushed pushed, CancellationToken cancellation)
    {
        var projects = (await BindingsHoldingAsync(db, workspaceId, connectionId, pushed.Repository, cancellation)).Select(b => b.ProjectId).ToList();
        var open = await db.PullRequests
            .Where(p => projects.Contains(p.ProjectId) && p.Repository == pushed.Repository && p.State == PullRequestState.Open && p.BaseBranch == pushed.Branch)
            .ToListAsync(cancellation);
        return open.Select(WhetherItMergesHandler.First).ToList();
    }

    private static async Task<OutgoingMessages> JudgeAsync(
        Pushed pushed,
        Guid workspaceId,
        Guid connectionId,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        SofasGitHubApp app,
        TimeProvider time,
        ILogger logger,
        CancellationToken cancellation,
        int asked = 0)
    {
        if (!PushRules.IsByTheApp(pushed, await app.BotAsync(cancellation)))
        {
            return [];
        }

        var mergingBeforeReadingCodesOwnPushes =
            await db.MergeQueue.Where(q => q.Repository == pushed.Repository && q.MergingSince != null).ToListAsync(cancellation);
        var madeByCode = (await db.PushesByCode.Where(u => u.Ref == pushed.Ref).ToListAsync(cancellation))
            .FirstOrDefault(made => PushRules.IsMadeByCode(made, pushed));
        if (madeByCode is not null)
        {
            db.PushesByCode.Remove(madeByCode);
            await db.SaveChangesAsync(cancellation);
            logger.LogInformation("The push to {Ref} in {Repository} is Code's own: {Why}", pushed.Ref, pushed.Repository, madeByCode.Why);
            return [];
        }

        if (PushRules.AwaitsAMergeInto(pushed, mergingBeforeReadingCodesOwnPushes) && asked < PushRules.MostTimesAPushAwaitsAMerge)
        {
            logger.LogInformation("The push to {Ref} in {Repository} waits for Code's merge into it to conclude", pushed.Ref, pushed.Repository);
            return [new JudgeThePushAgain(workspaceId, connectionId, pushed, asked + 1).DelayedFor(PushRules.APushAwaitsAMergeFor)];
        }

        var bindings = await BindingsHoldingAsync(db, workspaceId, connectionId, pushed.Repository, cancellation);
        if (bindings.Count == 0)
        {
            return [];
        }

        var now = time.GetUtcNow();
        var grants = await db.Grants.Where(g => g.WorkspaceId == workspaceId && g.RunEndedAt == null && g.ExpiresAt > now).ToListAsync(cancellation);
        var verdict = PushRules.Judge(pushed, grants, now);
        if (verdict.Allowed)
        {
            return [];
        }

        var undone = await UndoAsync(pushed, connectionId, db, connections, gitHub, now, logger, cancellation);
        logger.LogWarning("Code caught a push outside its Sandbox: {Why} {Undone}", verdict.Why,
            undone ? "Code put it back." : "Code couldn't put it back.");
        var project = grants.FirstOrDefault(g => verdict.RunsThatCouldHavePushed.Contains(g.RunId))?.ProjectId ?? bindings[0].ProjectId;
        return
        [
            new PushOutsideItsSandboxCaught(workspaceId, project, pushed.Repository, pushed.Ref, pushed.Before, pushed.After,
                undone, verdict.RunsThatCouldHavePushed, verdict.Why!),
        ];
    }

    private static async Task<bool> UndoAsync(
        Pushed pushed,
        Guid connectionId,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        DateTimeOffset now,
        ILogger logger,
        CancellationToken cancellation)
    {
        var undone = PushByCode.Leaving(pushed.Repository, pushed.Ref, PushRules.PutBackTo(pushed), CodesPush.Undoing, now);
        db.PushesByCode.Add(undone);
        await db.SaveChangesAsync(cancellation);
        try
        {
            var token = await connections.ToChangeRefsOfAsync(connectionId, pushed.Repository, cancellation);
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
            db.PushesByCode.Remove(undone);
            await db.SaveChangesAsync(cancellation);
            return false;
        }
    }

    private static async Task<List<CodeBinding>> BindingsHoldingAsync(
        CodeDb db, Guid workspaceId, Guid connectionId, string repository, CancellationToken cancellation) =>
        (await db.Bindings.Where(b => b.WorkspaceId == workspaceId && b.ConnectionId == connectionId && !b.Removed).ToListAsync(cancellation))
        .Where(b => BindingRules.Holds(b, workspaceId, connectionId, repository))
        .ToList();
}
