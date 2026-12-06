using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Sofa.Knowledge.Bindings;
using Sofa.Knowledge.Reading;

namespace Sofa.Knowledge.GitHub;

public sealed class GitHubContents(HttpClient gitHub, ConnectionsTokens tokens)
{
    private const string File = "file";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public static void Configure(HttpClient http, GitHubApiOptions options)
    {
        http.BaseAddress = options.ApiAddress;
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Sofa", "1.0"));
    }

    public async Task<KnowledgeOnGitHub> ReadAsync(KeptBinding binding, string? commitAlreadyRead, CancellationToken cancellation)
    {
        var token = await tokens.ToReadContentsOfAsync(binding.ConnectionId, binding.Repository, cancellation);
        var repository = await GetAsync<RepositoryOnGitHub>(token, $"repos/{binding.Repository}", cancellation)
            ?? throw new HttpRequestException($"GitHub has no Repository {binding.Repository}, or Sofa may not read it.");
        var head = await GetAsync<RefOnGitHub>(token, $"repos/{binding.Repository}/git/ref/heads/{repository.DefaultBranch}", cancellation)
            ?? throw new HttpRequestException($"{binding.Repository} has no main branch {repository.DefaultBranch} yet.");
        var commit = head.Object.Sha;
        if (commit == commitAlreadyRead)
        {
            return new KnowledgeOnGitHub(commit, Read: false, null, []);
        }

        var glossary = await GetAsync<ContentOnGitHub>(token, ContentsPath(binding.Repository, binding.GlossaryFile, commit), cancellation);
        var listed = await GetListAsync(token, ContentsPath(binding.Repository, binding.DecisionsFolder.TrimEnd('/'), commit), cancellation);
        var decisions = new List<DecisionFile>();
        foreach (var named in listed.Where(content => content.Type == File && DecisionRules.NumberOf(content.Name) is not null))
        {
            var file = await GetAsync<ContentOnGitHub>(token, ContentsPath(binding.Repository, $"{binding.DecisionsFolder}{named.Name}", commit), cancellation);
            decisions.Add(new DecisionFile(named.Name, TextOf(file)));
        }

        return new KnowledgeOnGitHub(commit, Read: true, glossary is { Type: File } ? TextOf(glossary) : null, decisions);
    }

    private static string ContentsPath(string repository, string path, string commit) =>
        $"repos/{repository}/contents/{string.Join('/', path.Split('/').Select(Uri.EscapeDataString))}?ref={commit}";

    private static string TextOf(ContentOnGitHub? file) =>
        file is { Content: { } content, Encoding: "base64" } ? Encoding.UTF8.GetString(Convert.FromBase64String(content)) : file?.Content ?? "";

    private async Task<IReadOnlyList<ContentOnGitHub>> GetListAsync(string token, string path, CancellationToken cancellation)
    {
        using var response = await SendAsync(token, path, cancellation);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return [];
        }

        await EnsureSucceededAsync(response, cancellation);
        using var listed = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellation), cancellationToken: cancellation);
        return listed.RootElement.ValueKind == JsonValueKind.Array ? listed.RootElement.Deserialize<List<ContentOnGitHub>>(Json)! : [];
    }

    private async Task<T?> GetAsync<T>(string token, string path, CancellationToken cancellation) where T : class
    {
        using var response = await SendAsync(token, path, cancellation);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSucceededAsync(response, cancellation);
        using var read = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellation), cancellationToken: cancellation);
        return read.RootElement.ValueKind == JsonValueKind.Object ? read.RootElement.Deserialize<T>(Json) : null;
    }

    private async Task<HttpResponseMessage> SendAsync(string token, string path, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path)
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) },
        };
        return await gitHub.SendAsync(request, cancellation);
    }

    private static async Task EnsureSucceededAsync(HttpResponseMessage response, CancellationToken cancellation)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"GitHub answered {(int)response.StatusCode} {response.ReasonPhrase}: {await response.Content.ReadAsStringAsync(cancellation)}",
                null, response.StatusCode);
        }
    }
}
