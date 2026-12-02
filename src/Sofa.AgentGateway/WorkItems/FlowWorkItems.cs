using System.Net;
using Sofa.Contracts;
using Sofa.Contracts.Flow;

namespace Sofa.AgentGateway.WorkItems;

public sealed class FlowWorkItems(HttpClient flow)
{
    public static readonly Uri Address = new($"http://{SofaServices.Flow}");

    public async Task<WorkItemDetails?> WorkItemAsync(Guid workspaceId, Guid workItemId, CancellationToken cancellation)
    {
        using var response = await flow.GetAsync($"/workspaces/{workspaceId}/work-items/{workItemId}", cancellation);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<WorkItemDetails>(cancellation);
    }
}
