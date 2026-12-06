using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Sofa.IntegrationTests;

public sealed class GitDataOnFake
{
    private const string TreeOfCommit = "tree-of-";

    private readonly ConcurrentDictionary<(string Repository, string Tree), IReadOnlyDictionary<string, string>> _trees = new();
    private long _lastTree;
    private long _lastCommit;

    public ConcurrentQueue<CommitMadeOnFake> CommitsMade { get; } = new();

    public void Serve(
        WebApplication server,
        Func<HttpRequest, bool> byTheInstallation,
        Func<string, string, IReadOnlyDictionary<string, string>> filesAt,
        Action<string, string, IReadOnlyDictionary<string, string>> keepFiles)
    {
        server.MapGet("/repos/{owner}/{repo}/git/commits/{sha}", (string owner, string repo, string sha, HttpRequest request) =>
            byTheInstallation(request) ? Results.Json(new { sha, tree = new { sha = $"{TreeOfCommit}{sha}" } }) : Results.Unauthorized());

        server.MapPost("/repos/{owner}/{repo}/git/trees", async (string owner, string repo, HttpRequest request) =>
        {
            if (!byTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            var repository = $"{owner}/{repo}";
            var making = await JsonSerializer.DeserializeAsync<JsonElement>(request.Body);
            var baseTree = making.GetProperty("base_tree").GetString()!;
            var files = new Dictionary<string, string>(baseTree.StartsWith(TreeOfCommit, StringComparison.Ordinal)
                ? filesAt(repository, baseTree[TreeOfCommit.Length..])
                : _trees.GetValueOrDefault((repository, baseTree), new Dictionary<string, string>()));
            foreach (var entry in making.GetProperty("tree").EnumerateArray())
            {
                files[entry.GetProperty("path").GetString()!] = entry.GetProperty("content").GetString()!;
            }

            var tree = $"{Interlocked.Increment(ref _lastTree) + 700_000:D40}".Replace('0', 'f');
            _trees[(repository, tree)] = files;
            return Results.Json(new { sha = tree }, statusCode: StatusCodes.Status201Created);
        });

        server.MapPost("/repos/{owner}/{repo}/git/commits", async (string owner, string repo, HttpRequest request) =>
        {
            if (!byTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            var repository = $"{owner}/{repo}";
            var making = await JsonSerializer.DeserializeAsync<JsonElement>(request.Body);
            var commit = $"{Interlocked.Increment(ref _lastCommit) + 600_000:D40}".Replace('0', 'd');
            var files = _trees.GetValueOrDefault((repository, making.GetProperty("tree").GetString()!), new Dictionary<string, string>());
            keepFiles(repository, commit, files);
            CommitsMade.Enqueue(new CommitMadeOnFake(repository, commit, making.GetProperty("message").GetString()!,
                [.. making.GetProperty("parents").EnumerateArray().Select(parent => parent.GetString()!)], files));
            return Results.Json(new { sha = commit }, statusCode: StatusCodes.Status201Created);
        });
    }
}
