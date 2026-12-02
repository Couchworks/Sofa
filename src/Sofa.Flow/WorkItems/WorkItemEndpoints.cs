using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Flow;
using Sofa.Flow.Data;
using Sofa.Flow.Projects;

namespace Sofa.Flow.WorkItems;

public static class WorkItemEndpoints
{
    public static IEndpointRouteBuilder MapWorkItems(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/workspaces/{workspaceId:guid}/projects/{key}/work-items", WorkItemsOf);
        endpoints.MapGet("/workspaces/{workspaceId:guid}/projects/{key}/work-items/{workItemKey}", async (
            Guid workspaceId, string key, string workItemKey, FlowDb db, WorkItemMoves moves, CancellationToken cancellation) =>
            await DetailsAsync(await moves.FindAsync(workspaceId, key, workItemKey, cancellation), db, cancellation));
        endpoints.MapGet("/workspaces/{workspaceId:guid}/work-items/{workItemId:guid}", async (
            Guid workspaceId, Guid workItemId, FlowDb db, WorkItemMoves moves, CancellationToken cancellation) =>
            await DetailsAsync(await moves.FindAsync(workspaceId, workItemId, cancellation), db, cancellation));
        return endpoints;
    }

    private static async Task<IResult> DetailsAsync(WorkItem? workItem, FlowDb db, CancellationToken cancellation)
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
            workItem.IntegrationBranch));
    }

    private static List<string> KeysOf(IEnumerable<Guid> ids, IReadOnlyDictionary<Guid, string> keys) =>
        [.. ids.Select(id => keys.GetValueOrDefault(id, "?"))];

    private static string? RootKeyOf(WorkItem workItem, IReadOnlyDictionary<Guid, string> rootKeys) =>
        workItem.ParentId is { } parentId ? rootKeys.GetValueOrDefault(parentId) : null;

    private static async Task<IResult> WorkItemsOf(Guid workspaceId, string key, FlowDb db, CancellationToken cancellation)
    {
        var normalized = ProjectRules.NormalizeKey(key);
        var project = await db.Projects.AsNoTracking()
            .SingleOrDefaultAsync(p => p.WorkspaceId == workspaceId && p.Key == normalized, cancellation);
        if (project is null)
        {
            return Results.NotFound();
        }

        var workItems = await db.WorkItems.AsNoTracking()
            .Where(w => w.ProjectId == project.Id)
            .OrderByDescending(w => w.Number)
            .ToListAsync(cancellation);
        var rootKeys = workItems.ToDictionary(w => w.Id, w => w.Key);
        return Results.Ok(workItems
            .Select(w => new WorkItemSummary(
                w.Id, w.Key, w.Title, w.RequestId, w.Request, w.DelegatingUserId, w.OpenedAt, w.State, w.Phase, w.Track, RootKeyOf(w, rootKeys)))
            .ToList());
    }
}
