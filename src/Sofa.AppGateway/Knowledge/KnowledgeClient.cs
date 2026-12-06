using System.Net;
using Sofa.Contracts;
using Sofa.Contracts.Knowledge;

namespace Sofa.AppGateway.Knowledge;

public sealed class KnowledgeClient(HttpClient knowledge)
{
    public static readonly Uri Address = new($"http://{SofaServices.Knowledge}");

    public static readonly TimeSpan AnswersWithin = TimeSpan.FromSeconds(30);

    public async Task<List<ProposalDetails>> ProposalsOfARunAsync(Guid workspaceId, Guid runId, CancellationToken cancellation) =>
        (await knowledge.GetFromJsonAsync<List<ProposalDetails>>($"/workspaces/{workspaceId}/runs/{runId}/proposals", cancellation))!;

    public async Task<List<ProposalDetails>> ProposalsOfAWorkItemAsync(Guid workspaceId, Guid workItemId, CancellationToken cancellation) =>
        (await knowledge.GetFromJsonAsync<List<ProposalDetails>>($"/workspaces/{workspaceId}/work-items/{workItemId}/proposals", cancellation))!;

    public async Task<List<ProposalDetails>> ProposalsOfAProjectAsync(Guid workspaceId, Guid projectId, CancellationToken cancellation) =>
        (await knowledge.GetFromJsonAsync<List<ProposalDetails>>($"/workspaces/{workspaceId}/projects/{projectId}/proposals", cancellation))!;

    public async Task<ProposalDetails?> ProposalAsync(Guid workspaceId, Guid proposalId, CancellationToken cancellation)
    {
        using var response = await knowledge.GetAsync($"/workspaces/{workspaceId}/proposals/{proposalId}", cancellation);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProposalDetails>(cancellation);
    }
}
