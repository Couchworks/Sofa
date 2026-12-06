using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Sofa.Code.MergeQueue;
using Sofa.Contracts.Code;

namespace Sofa.Code.GitHub;

public sealed class GitHubRepositories(HttpClient gitHub)
{
    public const string NoCommit = "0000000000000000000000000000000000000000";

    private const string AFile = "100644";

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

    public async Task<PullRequestOnGitHub?> PullRequestAsync(string token, string repository, long number, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Get, $"repos/{repository}/pulls/{number}");
        using var response = await gitHub.SendAsync(request, cancellation);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSucceeded(response, cancellation);
        return await response.Content.ReadFromJsonAsync<PullRequestOnGitHub>(Json, cancellation);
    }

    public async Task PutRefBackAsync(string token, string repository, string gitRef, string before, CancellationToken cancellation)
    {
        var name = gitRef["refs/".Length..];
        using var request = As(token, HttpMethod.Patch, $"repos/{repository}/git/refs/{name}");
        request.Content = JsonContent.Create(new { sha = before, force = true });
        using var response = await gitHub.SendAsync(request, cancellation);
        await EnsureSucceeded(response, cancellation);
    }

    public async Task DeleteRefAsync(string token, string repository, string gitRef, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Delete, $"repos/{repository}/git/refs/{gitRef["refs/".Length..]}");
        using var response = await gitHub.SendAsync(request, cancellation);
        if (response.StatusCode is not (HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity))
        {
            await EnsureSucceeded(response, cancellation);
        }
    }

    public async Task CreateRefAsync(string token, string repository, string gitRef, string sha, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Post, $"repos/{repository}/git/refs");
        request.Content = JsonContent.Create(new { @ref = gitRef, sha });
        using var response = await gitHub.SendAsync(request, cancellation);
        await EnsureSucceeded(response, cancellation);
    }

    public async Task<string> DefaultBranchAsync(string token, string repository, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Get, $"repos/{repository}");
        using var response = await gitHub.SendAsync(request, cancellation);
        await EnsureSucceeded(response, cancellation);
        return (await response.Content.ReadFromJsonAsync<RepositoryOnGitHub>(Json, cancellation))?.DefaultBranch
            ?? throw new InvalidOperationException($"GitHub named no default branch of {repository}.");
    }

    public async Task<string?> HeadOfBranchAsync(string token, string repository, string branch, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Get, $"repos/{repository}/git/ref/heads/{branch}");
        using var response = await gitHub.SendAsync(request, cancellation);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSucceeded(response, cancellation);
        return (await response.Content.ReadFromJsonAsync<RefOnGitHub>(Json, cancellation))?.Object?.Sha;
    }

    public async Task<string> TreeOfCommitAsync(string token, string repository, string commit, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Get, $"repos/{repository}/git/commits/{commit}");
        using var response = await gitHub.SendAsync(request, cancellation);
        await EnsureSucceeded(response, cancellation);
        return (await response.Content.ReadFromJsonAsync<CommitOnGitHub>(Json, cancellation))?.Tree.Sha
            ?? throw new InvalidOperationException($"GitHub named no tree of {commit} in {repository}.");
    }

    public async Task<string> CreateTreeAsync(
        string token, string repository, string baseTree, IReadOnlyList<KnowledgeFile> files, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Post, $"repos/{repository}/git/trees");
        request.Content = JsonContent.Create(new
        {
            base_tree = baseTree,
            tree = files.Select(file => new { path = file.Path, mode = AFile, type = "blob", content = file.Content }),
        });
        return await ShaOfAsync(request, cancellation);
    }

    public async Task<string> CreateCommitAsync(
        string token, string repository, string message, string tree, string parent, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Post, $"repos/{repository}/git/commits");
        request.Content = JsonContent.Create(new { message, tree, parents = new[] { parent } });
        return await ShaOfAsync(request, cancellation);
    }

    private async Task<string> ShaOfAsync(HttpRequestMessage request, CancellationToken cancellation)
    {
        using var response = await gitHub.SendAsync(request, cancellation);
        await EnsureSucceeded(response, cancellation);
        return (await response.Content.ReadFromJsonAsync<GitObjectOnGitHub>(Json, cancellation))?.Sha
            ?? throw new InvalidOperationException($"GitHub named nothing it made for {request.RequestUri}.");
    }

    public async Task<BranchMerged> MergeBranchAsync(
        string token, string repository, string into, string branch, string message, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Post, $"repos/{repository}/merges");
        request.Content = JsonContent.Create(new { @base = into, head = branch, commit_message = message });
        using var response = await gitHub.SendAsync(request, cancellation);
        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            return new BranchMerged(null, Conflicting: true);
        }

        await EnsureSucceeded(response, cancellation);
        return response.StatusCode == HttpStatusCode.NoContent
            ? new BranchMerged(null, Conflicting: false)
            : new BranchMerged((await response.Content.ReadFromJsonAsync<CommitOfRefOnGitHub>(Json, cancellation))?.Sha, Conflicting: false);
    }

    public async Task<MergeAsked> MergeAsync(string token, string repository, long number, string? expectedHead, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Put, $"repos/{repository}/pulls/{number}/merge-async");
        request.Content = JsonContent.Create(new { sha = expectedHead, merge_action = "default" });
        using var response = await gitHub.SendAsync(request, cancellation);
        return response.StatusCode switch
        {
            HttpStatusCode.Accepted or HttpStatusCode.Conflict => new MergeAsked(true, false, null),
            HttpStatusCode.OK => new MergeAsked(true, true, null),
            _ => new MergeAsked(false, false,
                MergeQueueRules.WhyGitHubRefused((int)response.StatusCode, await response.Content.ReadAsStringAsync(cancellation))),
        };
    }

    public async Task<PullRequestOnGitHub> OpenPullRequestAsync(
        string token, string repository, string title, string head, string into, string body, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Post, $"repos/{repository}/pulls");
        request.Content = JsonContent.Create(new { title, head, @base = into, body });
        using var response = await gitHub.SendAsync(request, cancellation);
        await EnsureSucceeded(response, cancellation);
        return (await response.Content.ReadFromJsonAsync<PullRequestOnGitHub>(Json, cancellation))!;
    }

    public async Task UpdatePullRequestBodyAsync(string token, string repository, long number, string body, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Patch, $"repos/{repository}/pulls/{number}");
        request.Content = JsonContent.Create(new { body });
        using var response = await gitHub.SendAsync(request, cancellation);
        await EnsureSucceeded(response, cancellation);
    }

    public async Task CommentOnPullRequestAsync(string token, string repository, long number, string body, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Post, $"repos/{repository}/issues/{number}/comments");
        request.Content = JsonContent.Create(new { body });
        using var response = await gitHub.SendAsync(request, cancellation);
        await EnsureSucceeded(response, cancellation);
    }

    public async Task ClosePullRequestAsync(string token, string repository, long number, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Patch, $"repos/{repository}/pulls/{number}");
        request.Content = JsonContent.Create(new { state = "closed" });
        using var response = await gitHub.SendAsync(request, cancellation);
        await EnsureSucceeded(response, cancellation);
    }

    public async Task<IReadOnlyList<DeploymentOnGitHub>> DeploymentsAsync(
        string token, string repository, string commit, string environment, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Get,
            $"repos/{repository}/deployments?sha={commit}&environment={Uri.EscapeDataString(environment)}&per_page=100");
        using var response = await gitHub.SendAsync(request, cancellation);
        await EnsureSucceeded(response, cancellation);
        return await response.Content.ReadFromJsonAsync<List<DeploymentOnGitHub>>(Json, cancellation) ?? [];
    }

    public async Task<DeploymentStatusOnGitHub?> LatestStatusAsync(string token, string repository, long deploymentId, CancellationToken cancellation)
    {
        using var request = As(token, HttpMethod.Get, $"repos/{repository}/deployments/{deploymentId}/statuses?per_page=1");
        using var response = await gitHub.SendAsync(request, cancellation);
        await EnsureSucceeded(response, cancellation);
        return (await response.Content.ReadFromJsonAsync<List<DeploymentStatusOnGitHub>>(Json, cancellation))?.FirstOrDefault();
    }

    private static HttpRequestMessage As(string token, HttpMethod method, string path) =>
        new(method, path) { Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) } };

    private static async Task EnsureSucceeded(HttpResponseMessage response, CancellationToken cancellation)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"GitHub answered {(int)response.StatusCode} to {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri?.AbsolutePath}: "
                + await response.Content.ReadAsStringAsync(cancellation));
        }
    }
}
