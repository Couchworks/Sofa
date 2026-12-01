using Microsoft.EntityFrameworkCore;
using Sofa.Code.Data;
using Wolverine.EntityFrameworkCore;

namespace Sofa.Code.PullRequests;

public static class PullRequestEndpoints
{
    public static IEndpointRouteBuilder MapPullRequests(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/workspaces/{workspaceId:guid}/projects/{key}/work-items/{workItemKey}/pull-requests", OfWorkItem);
        return endpoints;
    }

    private static async Task<IResult> OfWorkItem(
        Guid workspaceId, string key, string workItemKey, IDbContextOutbox<CodeDb> outbox, CancellationToken cancellation)
    {
        var db = outbox.DbContext;
        var projectKey = key.Trim().ToUpperInvariant();
        var binding = await db.Bindings.AsNoTracking()
            .SingleOrDefaultAsync(b => b.WorkspaceId == workspaceId && b.ProjectKey == projectKey, cancellation);
        if (binding is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such Project.");
        }

        var wanted = workItemKey.Trim().ToUpperInvariant();
        var kept = await db.PullRequests.AsNoTracking()
            .Where(p => p.ProjectId == binding.ProjectId && p.WorkItemKey == wanted)
            .OrderBy(p => p.OpenedAt)
            .ToListAsync(cancellation);
        if (kept.Count > 0)
        {
            await outbox.SendAsync(new RefreshPullRequestsOfWorkItem(binding.ProjectId, wanted));
            await outbox.SaveChangesAndFlushMessagesAsync(cancellation);
        }

        return Results.Ok(kept.Select(p => p.AsRead).ToList());
    }
}
