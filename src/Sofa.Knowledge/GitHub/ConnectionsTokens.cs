using Sofa.Contracts;
using Sofa.Contracts.Connections;

namespace Sofa.Knowledge.GitHub;

public sealed class ConnectionsTokens(HttpClient connections)
{
    public static readonly Uri Address = new($"http://{SofaServices.Connections}");

    private static readonly IReadOnlyDictionary<string, string> ReadsContents =
        new Dictionary<string, string> { ["metadata"] = "read", ["contents"] = "read" };

    public async Task<string> ToReadContentsOfAsync(Guid connectionId, string repository, CancellationToken cancellation)
    {
        using var response = await connections.PostAsJsonAsync($"/connections/{connectionId}/installation-tokens",
            new InstallationTokenAsked([repository[(repository.IndexOf('/') + 1)..]], ReadsContents), cancellation);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Connections gave no token to read {repository}: it answered {(int)response.StatusCode}.");
        }

        return (await response.Content.ReadFromJsonAsync<InstallationToken>(cancellation))!.Token;
    }
}
