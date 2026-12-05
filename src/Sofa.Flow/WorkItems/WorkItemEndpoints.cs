using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Flow;
using Sofa.Flow.Data;
using Sofa.Flow.Projects;

namespace Sofa.Flow.WorkItems;

public static class WorkItemEndpoints
{
    public static IEndpointRouteBuilder MapWorkItems(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/workspaces/{workspaceId:guid}/work-items", WorkItemsOfTheWorkspace);
        endpoints.MapGet("/workspaces/{workspaceId:guid}/projects/{key}/work-items", WorkItemsOf);
        endpoints.MapGet("/workspaces/{workspaceId:guid}/projects/{key}/work-items/{workItemKey}", async (
            Guid workspaceId, string key, string workItemKey, FlowDb db, WorkItemMoves moves, CancellationToken cancellation) =>
            await DetailsAsync(await moves.FindAsync(workspaceId, key, workItemKey, cancellation), db, moves, cancellation));
        endpoints.MapGet("/workspaces/{workspaceId:guid}/work-items/{workItemId:guid}", async (
            Guid workspaceId, Guid workItemId, FlowDb db, WorkItemMoves moves, CancellationToken cancellation) =>
            await DetailsAsync(await moves.FindAsync(workspaceId, workItemId, cancellation), db, moves, cancellation));
        return endpoints;
    }

    private static async Task<IResult> DetailsAsync(WorkItem? workItem, FlowDb db, WorkItemMoves moves, CancellationToken cancellation)
    {
        if (workItem is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such Work Item.");
        }

        var questions = await db.Questions.AsNoTracking()
            .Where(q => q.WorkItemId == workItem.Id)
            .OrderBy(q => q.AskedAt)
            .ToListAsync(cancellation);
        var family = await db.WorkItems.AsNoTracking()
            .Include(w => w.PhaseEnds)
            .Where(w => w.Id == workItem.ParentId || w.ParentId == workItem.Id || (workItem.ParentId != null && w.ParentId == workItem.ParentId))
            .ToListAsync(cancellation);
        var keys = family.ToDictionary(w => w.Id, w => w.Key);
        var root = family.SingleOrDefault(w => w.Id == workItem.ParentId);
        var children = family.Where(w => w.ParentId == workItem.Id).OrderBy(w => w.PlaceInPlan).ToList();
        var runs = workItem.Runs.ToDictionary(r => r.RunId);
        var rootsOfTheProject = workItem.IsAChild
            ? []
            : await db.WorkItems.AsNoTracking().Where(w => w.ProjectId == workItem.ProjectId && w.ParentId == null).OrderBy(w => w.Number).ToListAsync(cancellation);
        var requestsOfTheProject = rootsOfTheProject.Where(w => !w.IsAFollowUp).ToList();
        var followUps = rootsOfTheProject.Where(w => w.RequestId == workItem.RequestId && w.IsAFollowUp && w.Id != workItem.Id).ToList();
        var followedUpKeys = await FollowedUpKeysAsync(db, [.. followUps.Select(f => f.FollowsUp!.Value), .. workItem.FollowsUp is { } id ? [id] : Array.Empty<Guid>()],
            cancellation);
        var agentNames = await db.Agents.AsNoTracking()
            .Where(a => a.ProjectId == workItem.ProjectId)
            .ToDictionaryAsync(a => a.Id, a => a.Name, cancellation);
        return Results.Ok(new WorkItemDetails(
            workItem.Id, workItem.Key, workItem.Title, workItem.ProjectId, workItem.RequestId, workItem.Request,
            workItem.DelegatingUserId, workItem.OpenedAt, questions.Select(q => q.Details).ToList(),
            workItem.State, workItem.Phase, workItem.Track, workItem.TrackChosenByAUser, workItem.Waiting,
            workItem.Runs.OrderBy(r => r.StartedAt).ThenBy(r => r.PlaceInStep).ThenBy(r => r.RunId)
                .Select(r => r.DetailsNaming(r.AgentId is { } agentId ? agentNames.GetValueOrDefault(agentId) : null))
                .ToList(),
            workItem.PhaseEnds.OrderBy(e => e.EndedAt)
                .Select(e => e.Details with { Children = runs.GetValueOrDefault(e.RunId)?.Children })
                .ToList(),
            workItem.PullRequest, workItem.DoneAt,
            workItem.Findings.OrderBy(f => f.Number)
                .Select(f => f.DetailsNaming(f.ReviewerId is { } reviewerId ? agentNames.GetValueOrDefault(reviewerId) : null))
                .ToList(),
            root is null ? null : new WorkItemRef(root.Key, root.Title, root.Id),
            workItem.IsAChild
                ? new PartOfItsRoot(workItem.PlaceInPlan ?? 0, workItem.Covers ?? "", workItem.AcceptanceCriteria, KeysOf(workItem.BlockedBy, keys),
                    root?.Split.RunsItsChildrenRead ?? [])
                : null,
            [.. children.Select(c => new ChildOfAWorkItem(c.Id, c.Key, c.Title, c.State, c.Phase, c.Waiting, c.PullRequest, KeysOf(c.BlockedBy, keys)))],
            workItem.IntegrationBranch,
            workItem.Preview,
            workItem.Showcase.Guide,
            workItem.Showcase.EarlierGuides,
            workItem.Validate.DetailsIn(await moves.FlowOfAsync(workItem.ProjectId, cancellation)),
            workItem.IsAChild || workItem.IsAFollowUp ? null : BlocksOf(workItem, requestsOfTheProject),
            workItem.IsAChild || workItem.IsAFollowUp ? null : StackOf(workItem, requestsOfTheProject),
            await FollowsUpAsync(db, workItem, followedUpKeys, cancellation),
            workItem.IsAChild
                ? null
                : [.. followUps.Select(f => new RequestFollowUp(f.Key, f.Title, f.State, f.Phase, followedUpKeys.GetValueOrDefault(f.FollowsUp!.Value, "?"),
                    f.FollowsUpFinding ?? 0))]));
    }

    private static async Task<Dictionary<Guid, string>> FollowedUpKeysAsync(FlowDb db, IReadOnlyList<Guid> ids, CancellationToken cancellation) =>
        await db.WorkItems.AsNoTracking().Where(w => ids.Contains(w.Id)).ToDictionaryAsync(w => w.Id, w => w.Key, cancellation);

    private static async Task<FollowUpOfAFinding?> FollowsUpAsync(
        FlowDb db, WorkItem workItem, IReadOnlyDictionary<Guid, string> followedUpKeys, CancellationToken cancellation)
    {
        if (workItem is not { FollowsUp: { } raisedIn, FollowsUpFinding: { } number })
        {
            return null;
        }

        var title = await db.Findings.AsNoTracking().Where(f => f.WorkItemId == raisedIn && f.Number == number).Select(f => f.Title).SingleOrDefaultAsync(cancellation);
        return new FollowUpOfAFinding(followedUpKeys.GetValueOrDefault(raisedIn, "?"), number, title ?? workItem.Title);
    }

    private static RequestStack StackOf(WorkItem root, IReadOnlyCollection<WorkItem> rootsOfTheProject)
    {
        static StackedRequest Stacked(WorkItem w) =>
            new(w.Key, w.Title, w.State, w.Phase, w.AcceptedAt is not null || w.Validation == ValidationStanding.Accepted, w.AcceptedWith);
        return new RequestStack(
            [.. RequestStacks.Below(root, rootsOfTheProject).Select(Stacked)],
            [.. RequestStacks.Above(root, rootsOfTheProject).Select(Stacked)]);
    }

    private static RequestBlocks BlocksOf(WorkItem root, IReadOnlyCollection<WorkItem> related)
    {
        RequestBlock BlockOf(WorkItem w) =>
            new(w.Key, w.Title, w.State, w.Phase, w.Corrects == root.RequestId || (root.Corrects is { } corrected && corrected == w.RequestId));
        return new RequestBlocks(
            [.. related.Where(w => root.BlockedByRequests.Contains(w.RequestId)).Select(BlockOf)],
            [.. related.Where(w => w.BlockedByRequests.Contains(root.RequestId)).Select(BlockOf)]);
    }

    private static List<string> KeysOf(IEnumerable<Guid> ids, IReadOnlyDictionary<Guid, string> keys) =>
        [.. ids.Select(id => keys.GetValueOrDefault(id, "?"))];

    private static async Task<IResult> WorkItemsOf(Guid workspaceId, string key, FlowDb db, CancellationToken cancellation)
    {
        var project = await db.Projects.AsNoTracking().OfKeyAsync(workspaceId, key, cancellation);
        if (project is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(await SummariesAsync(db, workspaceId, db.WorkItems.Where(w => w.ProjectId == project.Id), cancellation));
    }

    private static async Task<IResult> WorkItemsOfTheWorkspace(
        Guid workspaceId,
        [FromQuery] WorkItemState[]? state,
        [FromQuery] PhaseName[]? phase,
        [FromQuery] string[]? project,
        Guid? delegatingUser,
        FlowDb db,
        CancellationToken cancellation)
    {
        var workItems = db.WorkItems.Where(w => w.WorkspaceId == workspaceId);
        if (state is { Length: > 0 })
        {
            workItems = workItems.Where(w => state.Contains(w.State));
        }

        if (phase is { Length: > 0 })
        {
            workItems = workItems.Where(w => w.Phase != null && phase.Contains(w.Phase.Value));
        }

        if (project is { Length: > 0 })
        {
            var projectIds = db.Projects.Where(p => p.WorkspaceId == workspaceId && project.Contains(p.Key)).Select(p => p.Id);
            workItems = workItems.Where(w => projectIds.Contains(w.ProjectId));
        }

        if (delegatingUser is { } userId)
        {
            workItems = workItems.Where(w => w.DelegatingUserId == userId);
        }

        return Results.Ok(await SummariesAsync(db, workspaceId, workItems, cancellation));
    }

    private static async Task<List<WorkItemSummary>> SummariesAsync(
        FlowDb db, Guid workspaceId, IQueryable<WorkItem> workItems, CancellationToken cancellation)
    {
        var found = await workItems.AsNoTracking().OrderByDescending(w => w.OpenedAt).ThenByDescending(w => w.Number).ToListAsync(cancellation);
        var rootIds = found.Where(w => w.ParentId is not null).Select(w => w.ParentId!.Value)
            .Concat(found.Where(w => w.FollowsUp is not null).Select(w => w.FollowsUp!.Value)).Distinct().ToList();
        var rootKeys = await db.WorkItems.AsNoTracking().Where(w => rootIds.Contains(w.Id)).ToDictionaryAsync(w => w.Id, w => w.Key, cancellation);
        var projectKeys = await db.Projects.AsNoTracking().Where(p => p.WorkspaceId == workspaceId).ToDictionaryAsync(p => p.Id, p => p.Key, cancellation);
        return [.. found.Select(w => new WorkItemSummary(
            w.Id, w.Key, w.Title, w.RequestId, w.Request, w.DelegatingUserId, w.OpenedAt, w.State, w.Phase, w.Track,
            w.ParentId is { } parentId ? rootKeys.GetValueOrDefault(parentId) : null,
            projectKeys.GetValueOrDefault(w.ProjectId, ""),
            w.Waiting,
            w.DoneAt,
            w.PreviewAddress,
            w.FollowsUp is { } followsUp ? rootKeys.GetValueOrDefault(followsUp) : null))];
    }
}
