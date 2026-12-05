using Microsoft.EntityFrameworkCore;
using Sofa.Code.Data;
using Sofa.Code.GitHub;
using Sofa.Code.PullRequests;
using Sofa.Code.Pushes;
using Sofa.Contracts.Code;
using Wolverine;

namespace Sofa.Code.MergeQueue;

public static class IntegrationBranchHandler
{
    public const string Queue = "integration-branches";

    public static async Task<OutgoingMessages> Handle(
        MakeIntegrationBranch making,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        TimeProvider time,
        ILogger<MakeIntegrationBranch> logger,
        CancellationToken cancellation)
    {
        var binding = await db.Bindings.SingleOrDefaultAsync(
            b => b.ProjectId == making.ProjectId && b.WorkspaceId == making.WorkspaceId && !b.Removed, cancellation);
        if (binding is null || binding.Repositories.Count == 0)
        {
            logger.LogWarning("Code knows no Repositories of the Project of {Key}, so it made no Integration branch", making.RootKey);
            return [];
        }

        var starts = new List<IntegrationBranchStart>();
        foreach (var repository in binding.Repositories)
        {
            var token = await connections.ToChangeRefsOfAsync(binding.ConnectionId, repository, cancellation);
            var made = await gitHub.HeadOfBranchAsync(token, repository, making.Branch, cancellation) is not null;
            if (made && making.Merging is not { Count: > 0 })
            {
                continue;
            }

            var mainBranch = await gitHub.DefaultBranchAsync(token, repository, cancellation);
            var head = await gitHub.HeadOfBranchAsync(token, repository, mainBranch, cancellation)
                ?? throw new InvalidOperationException($"{repository} has no {mainBranch} to make {making.Branch} from.");
            if (!made)
            {
                db.PushesByCode.Add(PushByCode.Leaving(repository, PushRules.Branches + making.Branch, head, CodesPush.IntegrationBranch, time.GetUtcNow()));
            }

            if (making.Merging is { Count: > 0 })
            {
                db.IntegrationBranchesUnderMerge.Add(IntegrationBranchUnderMerge.Of(repository, making.Branch, time.GetUtcNow()));
            }

            starts.Add(new IntegrationBranchStart(repository, mainBranch, head));
        }

        return starts.Count == 0
            ? [Made(making)]
            : [new CreateIntegrationBranchOnGitHub(making, binding.ConnectionId, starts)];
    }

    public static async Task<OutgoingMessages> Handle(
        CreateIntegrationBranchOnGitHub creating,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        TimeProvider time,
        ILogger<CreateIntegrationBranchOnGitHub> logger,
        CancellationToken cancellation)
    {
        var making = creating.Making;
        var conflicting = new List<string>();
        foreach (var start in creating.Starts)
        {
            var token = await connections.ToChangeRefsOfAsync(creating.ConnectionId, start.Repository, cancellation);
            if (await gitHub.HeadOfBranchAsync(token, start.Repository, making.Branch, cancellation) is null)
            {
                await gitHub.CreateRefAsync(token, start.Repository, PushRules.Branches + making.Branch, start.Head, cancellation);
                logger.LogInformation("Code made {Key}'s Integration branch {Branch} in {Repository} from {Main} at {Head}",
                    making.RootKey, making.Branch, start.Repository, start.MainBranch, start.Head);
            }

            conflicting.AddRange(await MergeInAsync(making, start.Repository, token, db, gitHub, time, logger, cancellation));

            db.IntegrationBranchesUnderMerge.RemoveRange(await db.IntegrationBranchesUnderMerge
                .Where(m => m.Repository == start.Repository && m.Branch == making.Branch)
                .ToListAsync(cancellation));
        }

        return [Made(making, [.. conflicting.Distinct()])];
    }

    private static async Task<List<string>> MergeInAsync(
        MakeIntegrationBranch making,
        string repository,
        string token,
        CodeDb db,
        GitHubRepositories gitHub,
        TimeProvider time,
        ILogger logger,
        CancellationToken cancellation)
    {
        var conflicting = new List<string>();
        foreach (var branch in making.Merging ?? [])
        {
            if (await gitHub.HeadOfBranchAsync(token, repository, branch, cancellation) is null)
            {
                continue;
            }

            var merged = await gitHub.MergeBranchAsync(token, repository, making.Branch, branch,
                $"Merge {branch} into {making.Branch}, which it blocks", cancellation);
            if (merged.Commit is { } commit)
            {
                db.PushesByCode.Add(PushByCode.Leaving(repository, PushRules.Branches + making.Branch, commit, CodesPush.Merge, time.GetUtcNow()));
            }

            if (merged.Conflicting)
            {
                conflicting.Add(branch);
            }

            logger.LogInformation("Code merged {Branch} into {Key}'s Integration branch {Integration} in {Repository}: {Outcome}",
                branch, making.RootKey, making.Branch, repository, merged.Conflicting ? "conflicting" : merged.Commit ?? "nothing to merge");
        }

        return conflicting;
    }

    private static IntegrationBranchAnswer Made(MakeIntegrationBranch making, IReadOnlyList<string>? conflicting = null) =>
        new(making.WorkspaceId, making.ProjectId, making.RootKey, making.Branch, conflicting is { Count: > 0 } ? conflicting : null);

    public static async Task<OutgoingMessages> Handle(
        OpenIntegrationPullRequest opening,
        CodeDb db,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        TimeProvider time,
        ILogger<OpenIntegrationPullRequest> logger,
        CancellationToken cancellation)
    {
        var binding = await db.Bindings.SingleOrDefaultAsync(
            b => b.ProjectId == opening.ProjectId && b.WorkspaceId == opening.WorkspaceId && !b.Removed, cancellation);
        if (binding is null)
        {
            return [];
        }

        var mergedInto = await db.PullRequests
            .Where(p => p.ProjectId == opening.ProjectId && p.BaseBranch == opening.Branch && p.State == PullRequestState.Merged)
            .Select(p => p.Repository)
            .Distinct()
            .ToListAsync(cancellation);
        var outgoing = new OutgoingMessages();
        foreach (var repository in mergedInto.Order())
        {
            if (await db.PullRequests.AnyAsync(
                    p => p.ProjectId == opening.ProjectId && p.Repository == repository && p.HeadBranch == opening.Branch && p.State == PullRequestState.Open,
                    cancellation))
            {
                continue;
            }

            var token = await connections.ToOpenPullRequestsOfAsync(binding.ConnectionId, repository, cancellation);
            var mainBranch = await gitHub.DefaultBranchAsync(token, repository, cancellation);
            var opened = await gitHub.OpenPullRequestAsync(token, repository, opening.Title, opening.Branch, mainBranch, opening.Body, cancellation);
            if (await PullRequestTracking.SeeAsync(db, binding, repository, opened.Number, PullRequestRules.Seen(opened, time.GetUtcNow()), cancellation)
                is { } seen)
            {
                outgoing.Add((object)seen);
            }

            if (db.PullRequests.Local.SingleOrDefault(
                    p => p.ProjectId == opening.ProjectId && p.Repository == repository && p.Number == opened.Number) is { } kept)
            {
                outgoing.Add(CheckWhetherItMerges.First(kept));
            }

            logger.LogInformation("Code opened {Key}'s pull request {Repository}#{Number} from {Branch} into {Main}",
                opening.RootKey, repository, opened.Number, opening.Branch, mainBranch);
        }

        if (mergedInto.Count == 0)
        {
            logger.LogWarning("No child of {Key} was merged into {Branch}, so Code opened no pull request from it", opening.RootKey, opening.Branch);
        }

        return outgoing;
    }
}
