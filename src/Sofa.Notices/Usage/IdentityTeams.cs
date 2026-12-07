using System.Net;
using Sofa.Contracts;
using Sofa.Contracts.Identity;

namespace Sofa.Notices.Usage;

public sealed class IdentityTeams(HttpClient identity)
{
    public static readonly Uri Address = new($"http://{SofaServices.Identity}");

    public async Task<WorkspaceStanding> StandingOfAsync(Guid userId, Guid workspaceId, CancellationToken cancellation)
    {
        using var response = await identity.GetAsync($"/users/{userId}", cancellation);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return WorkspaceStanding.NotOfTheWorkspace;
        }

        response.EnsureSuccessStatusCode();
        var profile = await response.Content.ReadFromJsonAsync<UserProfile>(cancellation);
        return profile?.Workspaces.SingleOrDefault(w => w.Id == workspaceId) is { } workspace
            ? new WorkspaceStanding(workspace.IsAdmin, workspace.Teams.Select(t => t.Id).ToList())
            : WorkspaceStanding.NotOfTheWorkspace;
    }
}
