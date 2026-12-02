using System.Net;
using Sofa.Contracts;
using Sofa.Contracts.Identity;

namespace Sofa.AppGateway.Identity;

public sealed class IdentityUsers(HttpClient identity)
{
    public static readonly Uri Address = new($"http://{SofaServices.Identity}");

    public async Task<UserProfile?> ProfileOfAsync(Guid userId, CancellationToken cancellation)
    {
        using var response = await identity.GetAsync($"/users/{userId}", cancellation);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<UserProfile>(cancellation);
    }

    public async Task<List<WorkspaceTeam>> TeamsOfAsync(Guid workspaceId, CancellationToken cancellation) =>
        (await identity.GetFromJsonAsync<List<WorkspaceTeam>>($"/workspaces/{workspaceId}/teams", cancellation))!;

    public async Task<List<WorkspaceUserSummary>> UsersOfAsync(Guid workspaceId, CancellationToken cancellation) =>
        (await identity.GetFromJsonAsync<List<WorkspaceUserSummary>>($"/workspaces/{workspaceId}/users", cancellation))!;
}
