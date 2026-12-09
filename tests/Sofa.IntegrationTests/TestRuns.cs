using System.Net;
using System.Net.Http.Json;
using Sofa.Contracts;

namespace Sofa.IntegrationTests;

public sealed class TestRuns(SofaApp sofa)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async Task<(WebClientSignIn User, Guid UserId)> UserOfTheirOwnAsync(GitHubAccountOnFake account)
    {
        var userId = await sofa.UserOnceAsync(account);
        return (await sofa.SignedInWithGitHubAsync(account, Cancellation), userId);
    }

    public async Task<(WebClientSignIn User, Guid UserId)> UserOfNoTeamAsync(GitHubAccountOnFake account)
    {
        var (user, userId) = await UserOfTheirOwnAsync(account);
        var team = (await sofa.SetUp).FirstUser.TeamId;
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var removed = await ada.SendAsync(HttpMethod.Delete, $"{await WorkspaceApiAsync()}/teams/{team}/users/{userId}", null, Cancellation);
        removed.EnsureSuccessStatusCode();
        return (user, userId);
    }

    public async Task<Guid> StartAsync(
        Guid delegatingUserId, string phase, string? task = null, int? retryLimit = null, string? projectKey = null, string? previewAddress = null)
    {
        var project = projectKey ?? (await sofa.TheProjectForRuns).Key;
        using var flow = sofa.CreateHttpClient(SofaServices.Flow);
        using var started = await flow.PostAsJsonAsync("/diagnostics/test-runs", new
        {
            workspaceId = (await sofa.SetUp).FirstUser.WorkspaceId,
            projectKey = project,
            phase,
            delegatingUserId,
            task,
            retryLimit,
            previewAddress,
        }, Cancellation);
        Assert.Equal(HttpStatusCode.Accepted, started.StatusCode);
        return (await started.Content.ReadFromJsonAsync<TestRunStarted>(Cancellation))!.RunId;
    }

    public async Task<Run> UntilAsync(WebClientSignIn user, Guid runId, Func<Run, bool> until)
    {
        Run? last = null;
        return await EventuallyAsync(
            async () =>
            {
                using var read = await user.GetWithTokenAsync($"{await WorkspaceApiAsync()}/runs/{runId}", Cancellation);
                if (read.StatusCode != HttpStatusCode.OK)
                {
                    return null;
                }

                last = (await read.Content.ReadFromJsonAsync<NamedRun<Run>>(Cancellation))!.Run;
                return until(last) ? last : null;
            },
            () => $"Run {runId} never got there; it was last {last?.State}: {last?.Why}");
    }

    public async Task RunningContainerAsync(WebClientSignIn user, Guid runId)
    {
        await UntilAsync(user, runId, r => r.State == "Running");
        await EventuallyAsync(async () => (await TranscriptAsync(user, runId)).Entries.Count > 0 ? true : (bool?)null);
    }

    public Task<List<TranscriptEntry>> WholeTranscriptAsync(WebClientSignIn user, Guid runId) =>
        EventuallyAsync(async () =>
            (await TranscriptAsync(user, runId)).Entries is { Count: > 0 } entries
            && entries[^1].Text?.StartsWith("Ended:", StringComparison.Ordinal) == true
                ? entries
                : null);

    public async Task<Transcript> TranscriptAsync(WebClientSignIn user, Guid runId, int? after = null)
    {
        using var read = await user.GetWithTokenAsync(
            $"{await WorkspaceApiAsync()}/runs/{runId}/transcript{(after is { } line ? $"?after={line}" : "")}", Cancellation);
        read.EnsureSuccessStatusCode();
        var transcript = (await read.Content.ReadFromJsonAsync<Transcript>(Cancellation))!;
        Assert.Equal(transcript.Entries.OrderBy(e => e.Line).ThenBy(e => e.Part), transcript.Entries);
        return transcript;
    }

    public async Task<Runner> AddRunnerAsync(WebClientSignIn user, string kind, object runner)
    {
        using var created = await user.PostAsJsonAsync($"{await WorkspaceApiAsync()}/runners/{kind}", runner, Cancellation);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await created.Content.ReadFromJsonAsync<Runner>(Cancellation))!;
    }

    public async Task<List<Runner>> RunnersSeenByAsync(WebClientSignIn user)
    {
        using var response = await user.GetWithTokenAsync($"{await WorkspaceApiAsync()}/runners", Cancellation);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<Runner>>(Cancellation))!;
    }

    public async Task<string> LoggedByAsync(string service, Func<string, bool> matching) =>
        (await ServiceLogs.LoggedAsync(sofa, service, matching))[0];

    public async Task<string> WorkspaceApiAsync() => $"/api/workspaces/{(await sofa.SetUp).FirstUser.WorkspaceId}";

    public sealed record TestRunStarted(Guid RunId);

    public sealed record Run(
        Guid Id,
        string State,
        string? Why,
        string? RefusedAs,
        Guid? RunnerId,
        int Attempt,
        Guid? RetryOf,
        Guid? RetriedBy,
        bool WaitsForRetry,
        string? Outcome,
        DateTimeOffset? StartedAt,
        DateTimeOffset? EndedAt,
        Figures? Figures = null,
        Guid? AgentId = null,
        string? Level = null,
        string? PinnedVendor = null,
        string? Vendor = null,
        string? Model = null,
        string? ReasoningEffort = null);

    public sealed record Figures(int Turns, long DurationMs, decimal Cost, bool AtApiPrices, List<ModelTokens> Models, bool Unpriced = false);

    public sealed record ModelTokens(string Model, long Input, long Output, long CacheRead, long CacheWritten);

    public sealed record WorkItemFigures(int Runs, int RunsWithoutFigures, Figures? Total);

    public sealed record Transcript(Guid RunId, List<TranscriptEntry> Entries, int ReadUpToLine);

    public sealed record TranscriptEntry(
        int Line,
        int Part,
        string Role,
        string? Text,
        string? ToolName,
        System.Text.Json.JsonElement? ToolInput,
        bool ToolInputCut,
        string? ToolResult,
        bool ToolResultCut,
        int? ToolResultLine,
        DateTimeOffset At)
    {
        public string Everything => $"{Text} {ToolName} {ToolInput?.GetRawText()} {ToolResult}";
    }

    public sealed record Runner(
        Guid Id, string Name, string Kind, string Vendor, Owner Owner, int RunsAtOnce, bool HasApiKey, string? WorkerVolume, SignIn? SignIn,
        bool RunsAtOnceIsFixed = false);

    public sealed record Owner(string Kind, Guid Id);

    public sealed record SignIn(bool SignedIn, DateTimeOffset? EndsAt, DateTimeOffset? CheckedAt);
}
