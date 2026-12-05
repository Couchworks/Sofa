using System.Text;
using System.Text.Json;
using Sofa.Contracts;

namespace Sofa.IntegrationTests;

public static class GitHubWebhooks
{
    public static Task<HttpResponseMessage> LabeledAsync(
        SofaApp sofa, string repository, long number, string title, string label, GitHubAccountOnFake by, string[]? labels = null,
        string action = "labeled") =>
        DeliverAsync(sofa, "issues", new
        {
            action,
            label = new { name = label },
            issue = new
            {
                number, title, html_url = $"https://github.com/{repository}/issues/{number}",
                labels = (labels ?? [label]).Select(name => new { name }),
            },
            repository = new { full_name = repository },
            sender = UserOf(by),
            installation = new { id = FakeGitHub.InstallationId },
        });

    public static Task<HttpResponseMessage> CommentedAsync(
        SofaApp sofa, string repository, long number, long commentId, string body, GitHubAccountOnFake by) =>
        DeliverAsync(sofa, "issue_comment", new
        {
            action = "created",
            issue = new { number },
            comment = new { id = commentId, body, user = UserOf(by) },
            repository = new { full_name = repository },
            sender = UserOf(by),
            installation = new { id = FakeGitHub.InstallationId },
        });

    public static Task<HttpResponseMessage> PullRequestAsync(
        SofaApp sofa, string repository, long number, string action, string title, string headBranch, bool merged = false, string baseBranch = "main",
        string? headSha = null, string? mergeCommitSha = null, GitHubAccountOnFake? mergedBy = null) =>
        DeliverAsync(sofa, "pull_request", new
        {
            action,
            number,
            pull_request = new
            {
                number,
                title,
                html_url = $"https://github.com/{repository}/pull/{number}",
                state = action == "closed" ? "closed" : "open",
                merged,
                head = new { @ref = headBranch, sha = headSha },
                @base = new { @ref = baseBranch },
                merge_commit_sha = mergeCommitSha,
                created_at = DateTimeOffset.UtcNow.AddMinutes(-5),
                closed_at = action == "closed" ? DateTimeOffset.UtcNow : (DateTimeOffset?)null,
                merged_at = merged ? DateTimeOffset.UtcNow : (DateTimeOffset?)null,
                merged_by = mergedBy is null ? null : UserOf(mergedBy),
            },
            repository = new { full_name = repository, default_branch = "main" },
            sender = new { id = FakeGitHub.Ada.Id, login = FakeGitHub.Ada.Login, type = "User" },
            installation = new { id = FakeGitHub.InstallationId },
        });

    public static Task<HttpResponseMessage> PushedAsync(
        SofaApp sofa, string repository, string gitRef, string before, string after, string by, bool created = false) =>
        DeliverAsync(sofa, "push", new
        {
            @ref = gitRef,
            before,
            after,
            created,
            deleted = false,
            forced = false,
            repository = new { full_name = repository, default_branch = "main" },
            pusher = new { name = by },
            sender = new { login = by, type = by.EndsWith("[bot]", StringComparison.Ordinal) ? "Bot" : "User" },
            installation = new { id = FakeGitHub.InstallationId },
        });

    public static Task<HttpResponseMessage> DeploymentStatusAsync(SofaApp sofa, DeploymentStatusOnFake status) =>
        DeliverAsync(sofa, "deployment_status", new
        {
            action = "created",
            deployment_status = new
            {
                id = status.Id,
                state = status.State,
                environment = status.Environment,
                environment_url = status.EnvironmentUrl ?? "",
                log_url = status.LogUrl ?? "",
                description = status.Description ?? "",
                created_at = DateTimeOffset.UtcNow,
            },
            deployment = new { id = status.DeploymentId, sha = status.Sha, @ref = "sofa/branch", environment = status.Environment },
            repository = new { full_name = status.Repository, default_branch = "main" },
            sender = new { login = "github-actions[bot]", type = "Bot" },
            installation = new { id = FakeGitHub.InstallationId },
        });

    public static async Task<HttpResponseMessage> SendAsync(SofaApp sofa, string gitHubEvent, byte[] body, Guid deliveryId, string signature)
    {
        using var gateway = sofa.CreateHttpClient(SofaServices.AppGateway);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/webhooks/github")
        {
            Content = new ByteArrayContent(body) { Headers = { { "Content-Type", "application/json" } } },
            Headers =
            {
                { "X-GitHub-Event", gitHubEvent },
                { "X-GitHub-Delivery", deliveryId.ToString() },
                { "X-Hub-Signature-256", signature },
            },
        };
        return await gateway.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> DeliverAsync(SofaApp sofa, string gitHubEvent, object payload)
    {
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));
        var response = await SendAsync(sofa, gitHubEvent, body, Guid.NewGuid(), sofa.GitHub.Sign(body));
        response.EnsureSuccessStatusCode();
        return response;
    }

    private static object UserOf(GitHubAccountOnFake account) => new { id = account.Id, login = account.Login, type = "User" };
}
