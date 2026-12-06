using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Knowledge;
using Sofa.Knowledge.Data;

namespace Sofa.Knowledge.Proposals;

public static class ProposalEndpoints
{
    public static IEndpointRouteBuilder MapProposals(this IEndpointRouteBuilder endpoints)
    {
        var workspace = endpoints.MapGroup("/workspaces/{workspaceId:guid}");
        workspace.MapGet("/work-items/{workItemId:guid}/proposals", (Guid workspaceId, Guid workItemId, KnowledgeDb db, CancellationToken cancellation) =>
            ProposalsAsync(db.Proposals.Where(p => p.WorkspaceId == workspaceId && p.WorkItemId == workItemId), cancellation));
        workspace.MapGet("/runs/{runId:guid}/proposals", (Guid workspaceId, Guid runId, KnowledgeDb db, CancellationToken cancellation) =>
            ProposalsAsync(db.Proposals.Where(p => p.WorkspaceId == workspaceId && p.RunId == runId), cancellation));
        return endpoints;
    }

    private static async Task<List<ProposalDetails>> ProposalsAsync(IQueryable<KeptProposal> proposals, CancellationToken cancellation) =>
        [.. (await proposals.AsNoTracking().OrderBy(p => p.ProposedAt).ThenBy(p => p.Place).ToListAsync(cancellation)).Select(p => p.Details)];
}
