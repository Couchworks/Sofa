using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Sofa.IntegrationTests;

public sealed class DeploymentsOnFake
{
    private readonly ConcurrentQueue<DeploymentStatusOnFake> _statuses = new();
    private long _lastId = 3_000;

    public ConcurrentQueue<(string Repository, string Sha)> Read { get; } = new();

    public DeploymentStatusOnFake Deploy(
        string repository, string sha, string state, string? environmentUrl = null, string environment = "preview",
        string? logUrl = null, string? description = null)
    {
        var deploymentId = _statuses.FirstOrDefault(s => s.Repository == repository && s.Sha == sha && s.Environment == environment)?.DeploymentId
            ?? Interlocked.Increment(ref _lastId);
        var status = new DeploymentStatusOnFake(repository, deploymentId, sha, environment, Interlocked.Increment(ref _lastId), state, environmentUrl,
            logUrl, description);
        _statuses.Enqueue(status);
        return status;
    }

    public void Serve(WebApplication server, Func<HttpRequest, bool> byTheInstallation)
    {
        server.MapGet("/repos/{owner}/{repo}/deployments", (string owner, string repo, string sha, string environment, HttpRequest request) =>
        {
            if (!byTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            Read.Enqueue(($"{owner}/{repo}", sha));
            return Results.Json(_statuses
                .Where(s => s.Repository == $"{owner}/{repo}" && s.Sha == sha && s.Environment.Equals(environment, StringComparison.OrdinalIgnoreCase))
                .Select(s => s.DeploymentId).Distinct().OrderDescending()
                .Select(id => new { id, sha, environment }));
        });

        server.MapGet("/repos/{owner}/{repo}/deployments/{id:long}/statuses", (string owner, string repo, long id, HttpRequest request) =>
            byTheInstallation(request)
                ? Results.Json(_statuses.Where(s => s.DeploymentId == id).OrderByDescending(s => s.Id).Select(s => new
                {
                    id = s.Id,
                    state = s.State,
                    environment = s.Environment,
                    environment_url = s.EnvironmentUrl,
                    log_url = s.LogUrl,
                    description = s.Description,
                    created_at = DateTimeOffset.UtcNow,
                }))
                : Results.Unauthorized());
    }
}
