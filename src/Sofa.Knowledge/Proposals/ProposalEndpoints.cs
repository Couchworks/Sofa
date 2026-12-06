using Microsoft.AspNetCore.Http.HttpResults;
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
        workspace.MapGet("/projects/{projectId:guid}/proposals", async (Guid workspaceId, Guid projectId, KnowledgeDb db, CancellationToken cancellation) =>
            (await db.Proposals.AsNoTracking().Where(p => p.WorkspaceId == workspaceId && p.ProjectId == projectId).ToListAsync(cancellation))
                .OrderBy(p => p.OpenFirst).ThenByDescending(p => p.ProposedAt).ThenBy(p => p.Place).Select(p => p.Details).ToList());
        workspace.MapGet("/proposals/{proposalId:guid}", async Task<Results<Ok<ProposalDetails>, NotFound>> (
            Guid workspaceId, Guid proposalId, KnowledgeDb db, CancellationToken cancellation) =>
            await db.Proposals.AsNoTracking().SingleOrDefaultAsync(p => p.Id == proposalId && p.WorkspaceId == workspaceId, cancellation) is { } proposal
                ? TypedResults.Ok(proposal.Details)
                : TypedResults.NotFound());
        return endpoints;
    }

    private static async Task<List<ProposalDetails>> ProposalsAsync(IQueryable<KeptProposal> proposals, CancellationToken cancellation) =>
        [.. (await proposals.AsNoTracking().OrderBy(p => p.ProposedAt).ThenBy(p => p.Place).ToListAsync(cancellation)).Select(p => p.Details)];
}
