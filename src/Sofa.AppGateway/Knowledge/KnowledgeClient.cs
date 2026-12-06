using Sofa.Contracts;
using Sofa.Contracts.Knowledge;

namespace Sofa.AppGateway.Knowledge;

public sealed class KnowledgeClient(HttpClient knowledge)
{
    public static readonly Uri Address = new($"http://{SofaServices.Knowledge}");

    public async Task<List<ProposalDetails>> ProposalsOfARunAsync(Guid workspaceId, Guid runId, CancellationToken cancellation) =>
        (await knowledge.GetFromJsonAsync<List<ProposalDetails>>($"/workspaces/{workspaceId}/runs/{runId}/proposals", cancellation))!;
}
