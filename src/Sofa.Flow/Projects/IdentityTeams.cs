using System.Net;
using Sofa.Contracts;
using Sofa.Contracts.Identity;

namespace Sofa.Flow.Projects;

public sealed class IdentityTeams(HttpClient identity)
{
    public static readonly Uri Address = new($"http://{SofaServices.Identity}");

    public async Task<TeamSummary?> TheWorkspacesTeamAsync(Guid workspaceId, CancellationToken cancellation)
    {
        using var response = await identity.GetAsync($"/workspaces/{workspaceId}/team", cancellation);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TeamSummary>(cancellation);
    }
}
