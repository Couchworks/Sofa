using System.Net;
using Sofa.Contracts;
using Sofa.Contracts.Code;
using Sofa.Contracts.Identity;

namespace Sofa.Flow.WorkItems;

public sealed class IdentityMergers(HttpClient identity)
{
    public static readonly Uri Address = new($"http://{SofaServices.Identity}");

    public async Task<MergedBy> UserOfAsync(Guid workspaceId, GitHubMerger merger, CancellationToken cancellation)
    {
        using var response = await identity.GetAsync($"/workspaces/{workspaceId}/users/by-github-account/{merger.AccountId}", cancellation);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return new MergedBy(null, merger.Login);
        }

        response.EnsureSuccessStatusCode();
        var holder = await response.Content.ReadFromJsonAsync<GitHubAccountHolder>(cancellation);
        return new MergedBy(holder?.UserId, merger.Login);
    }
}
