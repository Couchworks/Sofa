using System.Net;
using Sofa.Contracts;
using Sofa.Contracts.Identity;

namespace Sofa.Execution.Runs;

public sealed class IdentityTeams(HttpClient identity)
{
    public static readonly Uri Address = new($"http://{SofaServices.Identity}");

    public async Task<IReadOnlyCollection<Guid>> TeamsOfAsync(Guid userId, Guid workspaceId, CancellationToken cancellation) =>
        (await StandingOfAsync(userId, workspaceId, cancellation)).TeamIds;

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
