using Microsoft.AspNetCore.Http.HttpResults;
using Sofa.AppGateway.Access;
using Sofa.Contracts.Knowledge;

namespace Sofa.AppGateway.Knowledge;

public static class ProposalEndpoints
{
    public static RouteGroupBuilder MapProposals(this RouteGroupBuilder workspace)
    {
        workspace.MapGet("/runs/{runId:guid}/proposals", GetProposalsOfARun)
            .WithName("GetProposalsOfARun")
            .WithSummary("The decisions and Terms the Run proposed for its Project's Knowledge, in the order it proposed them, each with its state and any reason.");

        return workspace;
    }

    private static async Task<Ok<List<ProposalDetails>>> GetProposalsOfARun(
        Guid runId, SignedInWorkspaceUser user, KnowledgeClient knowledge, CancellationToken cancellation) =>
        TypedResults.Ok(await knowledge.ProposalsOfARunAsync(user.WorkspaceId, runId, cancellation));
}
