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
            if (await gitHub.HeadOfBranchAsync(token, repository, making.Branch, cancellation) is not null)
            {
                continue;
            }

            var mainBranch = await gitHub.DefaultBranchAsync(token, repository, cancellation);
            var head = await gitHub.HeadOfBranchAsync(token, repository, mainBranch, cancellation)
                ?? throw new InvalidOperationException($"{repository} has no {mainBranch} to make {making.Branch} from.");
            db.PushesByCode.Add(PushByCode.Leaving(repository, PushRules.Branches + making.Branch, head, CodesPush.IntegrationBranch, time.GetUtcNow()));
            starts.Add(new IntegrationBranchStart(repository, mainBranch, head));
        }

        return starts.Count == 0
            ? [Made(making)]
            : [new CreateIntegrationBranchOnGitHub(making, binding.ConnectionId, starts)];
    }

    public static async Task<OutgoingMessages> Handle(
        CreateIntegrationBranchOnGitHub creating,
        ConnectionsTokens connections,
        GitHubRepositories gitHub,
        ILogger<CreateIntegrationBranchOnGitHub> logger,
        CancellationToken cancellation)
    {
        var making = creating.Making;
        foreach (var start in creating.Starts)
        {
            var token = await connections.ToChangeRefsOfAsync(creating.ConnectionId, start.Repository, cancellation);
            if (await gitHub.HeadOfBranchAsync(token, start.Repository, making.Branch, cancellation) is not null)
            {
                continue;
            }

            await gitHub.CreateRefAsync(token, start.Repository, PushRules.Branches + making.Branch, start.Head, cancellation);
            logger.LogInformation("Code made {Key}'s Integration branch {Branch} in {Repository} from {Main} at {Head}",
                making.RootKey, making.Branch, start.Repository, start.MainBranch, start.Head);
        }

        return [Made(making)];
    }

    private static IntegrationBranchAnswer Made(MakeIntegrationBranch making) =>
        new(making.WorkspaceId, making.ProjectId, making.RootKey, making.Branch);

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
            if (await PullRequestTracking.SeeAsync(db, binding, repository, opened.Number, PullRequestEndpoints.Seen(opened, time.GetUtcNow()), cancellation)
                is { } seen)
            {
                outgoing.Add((object)seen);
            }

            if (db.PullRequests.Local.SingleOrDefault(
                    p => p.ProjectId == opening.ProjectId && p.Repository == repository && p.Number == opened.Number) is { } kept)
            {
                outgoing.Add(WhetherItMergesHandler.First(kept));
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
