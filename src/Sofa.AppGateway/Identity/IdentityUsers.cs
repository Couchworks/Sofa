using System.Net;
using System.Security.Claims;
using Sofa.Contracts;
using Sofa.Contracts.Identity;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Sofa.AppGateway.Identity;

public static class SignedInUser
{
    public static Guid? IdOf(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(Claims.Subject), out var userId) ? userId : null;
}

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

    public async Task<WorkspaceTeam?> TheWorkspacesTeamAsync(Guid workspaceId, CancellationToken cancellation) =>
        (await TeamsOfAsync(workspaceId, cancellation)).FirstOrDefault();

    public async Task<List<WorkspaceUserSummary>> UsersOfAsync(Guid workspaceId, CancellationToken cancellation) =>
        (await identity.GetFromJsonAsync<List<WorkspaceUserSummary>>($"/workspaces/{workspaceId}/users", cancellation))!;
}
