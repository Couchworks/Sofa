using Sofa.Contracts;
using Sofa.Contracts.Records;

namespace Sofa.AgentGateway.WorkItems;

public sealed class RecordsContributions(HttpClient records)
{
    public static readonly Uri Address = new($"http://{SofaServices.Records}");

    public async Task<IReadOnlyList<ContributionDetails>> OnAsync(Guid workspaceId, Guid workItemId, CancellationToken cancellation) =>
        (await records.GetFromJsonAsync<List<ContributionDetails>>(
            $"/workspaces/{workspaceId}/work-items/{workItemId}/contributions", cancellation))!;
}
