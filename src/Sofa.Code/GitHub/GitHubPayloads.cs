using System.Text.Json;

namespace Sofa.Code.GitHub;

public static class GitHubPayloads
{
    public const string PullRequest = "pull_request";
    public const string Push = "push";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public static PullRequestChanged? ReadPullRequest(string payload, DateTimeOffset receivedAt) =>
        Read<PullRequestPayload>(payload) is { Action: { } action, PullRequest: { } pull, Repository: { FullName: { } repository } repositoryInPayload }
            ? new PullRequestChanged(
                action,
                repository,
                pull.Number,
                pull.Title ?? "",
                pull.HtmlUrl ?? "",
                pull.Head?.Ref ?? "",
                pull.Base?.Ref ?? "",
                repositoryInPayload.DefaultBranch ?? "",
                Open: pull.State == "open",
                Merged: pull.Merged,
                At: pull.MergedAt ?? pull.ClosedAt ?? pull.UpdatedAt ?? pull.CreatedAt ?? receivedAt,
                HeadSha: pull.Head?.Sha,
                MergeCommitSha: pull.MergeCommitSha)
            : null;

    public static Pushed? ReadPush(string payload) =>
        Read<PushPayload>(payload) is { Ref: { } gitRef, Before: { } before, After: { } after, Repository: { FullName: { } repository } repositoryInPayload } push
            ? new Pushed(repository, gitRef, before, after, push.Created, push.Deleted, push.Sender?.Login, repositoryInPayload.DefaultBranch)
            : null;

    private static T? Read<T>(string payload) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(payload, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record PullRequestPayload(string? Action, PullInPayload? PullRequest, RepositoryInPayload? Repository);

    private sealed record PullInPayload(
        long Number, string? Title, string? HtmlUrl, string? State, bool Merged, RefInPayload? Head, RefInPayload? Base,
        DateTimeOffset? CreatedAt, DateTimeOffset? UpdatedAt, DateTimeOffset? ClosedAt, DateTimeOffset? MergedAt, string? MergeCommitSha = null);

    private sealed record RefInPayload(string? Ref, string? Sha = null);

    private sealed record PushPayload(
        string? Ref, string? Before, string? After, bool Created, bool Deleted, RepositoryInPayload? Repository, SenderInPayload? Sender);

    private sealed record RepositoryInPayload(string? FullName, string? DefaultBranch);

    private sealed record SenderInPayload(string? Login);
}
