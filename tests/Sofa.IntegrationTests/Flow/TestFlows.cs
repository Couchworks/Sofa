using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Sofa.IntegrationTests.Flow;

public sealed class TestFlows(SofaApp sofa, string repository = TestProjects.DemoRepository)
{
    public const string TheQuestion = "Should the toggle follow the system setting by default?";
    public const string TheAnswer = "Yes, follow the system setting.";

    private static readonly TimeSpan SettlesWithin = TimeSpan.FromSeconds(120);
    private static readonly SemaphoreSlim OneRunnerAtATime = new(1, 1);
    private static readonly HashSet<long> HaveARunner = [];

    private readonly TestRuns _runs = new(sofa);

    public string Repository => repository;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async Task<(WebClientSignIn User, Guid UserId)> UserWithARunnerAsync(GitHubAccountOnFake account, string runnerName, int runsAtOnce = 3)
    {
        var (user, userId) = await _runs.UserOfTheirOwnAsync(account);
        await RunnerOnceAsync(user, account, runnerName, runsAtOnce);
        return (user, userId);
    }

    private async Task RunnerOnceAsync(WebClientSignIn user, GitHubAccountOnFake account, string runnerName, int runsAtOnce)
    {
        await OneRunnerAtATime.WaitAsync(Cancellation);
        try
        {
            if (HaveARunner.Add(account.Id))
            {
                await _runs.AddRunnerAsync(user, "api-key", new { name = runnerName, apiKey = $"sk-ant-api03-{account.Login}-{Guid.NewGuid():N}", runsAtOnce, forTheTeam = false });
            }
        }
        finally
        {
            OneRunnerAtATime.Release();
        }
    }

    public async Task<JsonElement> ProjectAsync(
        string key, string label, Dictionary<string, string> instructions, string? specGate = null, string? previewEnvironment = null)
    {
        var workspaceId = (await sofa.SetUp).FirstUser.WorkspaceId;
        var project = await TestProjects.CreateAsync(sofa, key, label, keepsIssueState: true, requestRepository: repository, holdsAfterTriage: false,
            codeRepository: repository);
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        if (specGate is not null)
        {
            project = await TestProjects.ChangePhaseAsync(ada, workspaceId, project, "Spec", gate: specGate);
        }

        foreach (var (phase, said) in instructions)
        {
            project = await TestProjects.ChangePhaseAsync(ada, workspaceId, project, phase, instructions: said);
        }

        project = await TestProjects.ChangePreviewEnvironmentAsync(ada, workspaceId, project, previewEnvironment);

        await ProjectForRuns.RegisteredAsync(ada, workspaceId, key, Cancellation);
        var projectId = project.GetProperty("id").GetGuid();
        await EventuallyAsync(async () => await IntakeKnowsAsync(projectId) ? true : (bool?)null);
        return project;
    }

    public async Task ChangeAgentAsync(JsonElement project, string name, string instructions)
    {
        var workspaceId = (await sofa.SetUp).FirstUser.WorkspaceId;
        var key = project.GetProperty("key").GetString();
        var agent = project.GetProperty("agents").EnumerateArray().Single(a => a.GetProperty("name").GetString() == name);
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var changed = await ada.SendAsync(HttpMethod.Put, $"/api/workspaces/{workspaceId}/projects/{key}/agents/{agent.GetProperty("id").GetGuid()}", new
        {
            role = agent.GetProperty("role").GetString(),
            instructions,
            level = agent.GetProperty("level").GetString(),
            pinnedVendor = agent.GetProperty("pinnedVendor").GetString(),
        }, Cancellation);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
    }

    public async Task<WorkItem> WorkItemUntilAsync(WebClientSignIn user, JsonElement project, string key, Func<WorkItem, bool> until)
    {
        WorkItem? last = null;
        try
        {
            return await EventuallyAsync(async () =>
            {
                using var read = await user.GetWithTokenAsync(
                    $"{await _runs.WorkspaceApiAsync()}/projects/{project.GetProperty("key").GetString()}/work-items/{key}", Cancellation);
                last = read.StatusCode == HttpStatusCode.OK ? await read.Content.ReadFromJsonAsync<WorkItem>(Cancellation) : last;
                return last is not null && until(last) ? last : null;
            });
        }
        catch (OperationCanceledException) when (!Cancellation.IsCancellationRequested)
        {
            throw new TimeoutException($"{key} never got there; it was last {last?.State} in {last?.Phase}: {last?.Waiting?.Why}");
        }
    }

    public async Task<TestRuns.WorkItemFigures> FiguresAsync(WebClientSignIn user, JsonElement project, string key)
    {
        using var read = await user.GetWithTokenAsync(
            $"{await _runs.WorkspaceApiAsync()}/projects/{project.GetProperty("key").GetString()}/work-items/{key}/figures", Cancellation);
        read.EnsureSuccessStatusCode();
        return (await read.Content.ReadFromJsonAsync<TestRuns.WorkItemFigures>(Cancellation))!;
    }

    public async Task<HttpResponseMessage> DecideAsync(WebClientSignIn user, JsonElement project, string key, string decision, object body) =>
        await user.PostAsJsonAsync(
            $"{await _runs.WorkspaceApiAsync()}/projects/{project.GetProperty("key").GetString()}/work-items/{key}/{decision}", body, Cancellation);

    public async Task PullRequestOpenedAsync(WebClientSignIn user, JsonElement project, string key, long number, string head)
    {
        await WorkItemUntilAsync(user, project, key, w => w.Phase is "Implement" or "Review");
        sofa.GitHub.PullRequests[(repository, number)] = new PullRequestOnFake($"{key}: Add a theme switch", $"sofa/{key}", false, false, "main",
            HeadSha: head, Number: number, Url: $"https://github.com/{repository}/pull/{number}", Body: "Adds a theme switch.");
        await GitHubWebhooks.PullRequestAsync(sofa, repository, number, "opened", $"{key}: Add a theme switch", $"sofa/{key}", headSha: head);
    }

    public async Task<HttpResponseMessage> UndoAsync(WebClientSignIn user, JsonElement project, string key, string decision) =>
        await user.SendAsync(HttpMethod.Delete,
            $"{await _runs.WorkspaceApiAsync()}/projects/{project.GetProperty("key").GetString()}/work-items/{key}/{decision}", null, Cancellation);

    public async Task<List<InboxItem>> InboxAsync(WebClientSignIn user)
    {
        using var read = await user.GetWithTokenAsync($"{await _runs.WorkspaceApiAsync()}/inbox", Cancellation);
        read.EnsureSuccessStatusCode();
        return (await read.Content.ReadFromJsonAsync<List<InboxItem>>(Cancellation))!;
    }

    public Task<T> InboxUntilAsync<T>(WebClientSignIn user, Func<List<InboxItem>, T?> until) where T : class =>
        EventuallyAsync(async () => until(await InboxAsync(user)));

    public Task<CommentOnFake> ReportOnAsync(long issue, string phase) =>
        EventuallyAsync(() => Task.FromResult(sofa.GitHub.CommentsOn(repository, issue)
            .SingleOrDefault(c => c.Body.StartsWith($"### {phase} · ", StringComparison.Ordinal))));

    public async Task<string> BriefOfAsync(WebClientSignIn user, Guid runId)
    {
        var api = await _runs.WorkspaceApiAsync();
        return await EventuallyAsync(async () =>
        {
            using var read = await user.GetWithTokenAsync($"{api}/runs/{runId}", Cancellation);
            return read.StatusCode == HttpStatusCode.OK ? (await read.Content.ReadFromJsonAsync<NamedRun<RunWithItsBrief>>(Cancellation))?.Run.Brief : null;
        });
    }

    public static string WorkItemReadIn(List<TestRuns.TranscriptEntry> transcript) =>
        transcript.First(e => (e.ToolResult ?? "").Contains("## Contributions of earlier Runs", StringComparison.Ordinal)).ToolResult!;

    private async Task<bool> IntakeKnowsAsync(Guid projectId) =>
        await sofa.Database.ScalarAsync<long>("select count(*) from intake.request_bindings where project_id = @id", ("id", projectId)) == 1;

    public sealed record WorkItem(
        Guid Id,
        string Key,
        string State,
        string? Phase,
        string? Track,
        bool TrackChosenByAUser,
        Wait? Waiting,
        List<Question> Questions,
        List<WorkItemRun> Runs,
        List<PhaseEnd> PhaseEnds,
        PullRequest? PullRequest,
        List<Finding> Findings,
        Root? Root = null,
        Part? Part = null,
        List<Child>? Children = null,
        string? IntegrationBranch = null,
        Preview? Preview = null,
        Guide? Guide = null,
        List<Guide>? EarlierGuides = null,
        Validation? Validation = null,
        Blocks? Blocks = null,
        Guid? DelegatingUserId = null,
        Stack? Stack = null,
        FollowsUp? FollowsUp = null,
        List<FollowUp>? FollowUps = null);

    public sealed record FollowsUp(string Key, int Finding, string Title);

    public sealed record FollowUp(string Key, string Title, string State, string? Phase, string FollowsUpKey, int Finding);

    public sealed record Stack(List<StackedRequest> Below, List<StackedRequest> Above);

    public sealed record StackedRequest(string Key, string Title, string State, string? Phase, bool Accepted, string? AcceptedWith);

    public sealed record Blocks(List<Block> BlockedBy, List<Block> Blocking);

    public sealed record Block(string Key, string Title, string State, string? Phase, bool OfACorrection);

    public sealed record Validation(string Mode, bool ModeChosenForTheRequest, string? Head, string? Standing, Accept? Accept, bool MergeStarted);

    public sealed record Accept(string Head, Guid? ByUserId, string? ByGitHubLogin, string? With = null);

    public sealed record Guide(Guid RunId, string? Commit, string? PreviewAddress, List<Check> Checks);

    public sealed record Check(string Criterion, string? Address, List<string> Steps, string? Screenshot);

    public sealed record Preview(string State, string Commit, string? Address, string? Description, string? LogUrl);

    public sealed record Root(string Key, string Title);

    public sealed record Part(int Place, string Covers, List<string> AcceptanceCriteria, List<string> BlockedBy);

    public sealed record Child(string Key, string Title, string State, string? Phase, Wait? Waiting, PullRequest? PullRequest, List<string> BlockedBy);

    public sealed record PlannedChild(string Title, string Covers, List<string>? AcceptanceCriteria, List<int>? BlockedBy);

    public sealed record Finding(
        int Number, int Round, string Title, string? ReviewerName, bool Blocking, string? File, string? SettledAs, string? Reason, int? FixRound, string? FollowUpUrl, string? FollowUpKey = null);

    public sealed record Wait(Guid WaitId, string Kind, string Why, bool MayGoOnWithoutIt);

    public sealed record Question(Guid Id, string Text, string? Answer);

    public sealed record WorkItemRun(
        Guid RunId, string Phase, string? EndedAs, Guid? RetryOf, string Step, string? AgentName, bool GoneOnWithout, int Round);

    public sealed record PhaseEnd(
        Guid RunId, string Phase, string Gate, string Standing, string? Comment, string Outcome, bool RanOutOfRounds, List<PlannedChild>? Children = null);

    public sealed record PullRequest(long Number, string Url, string State);

    public sealed record InboxItem(Guid Id, string Kind, string? WorkItemKey, string Title, string Detail, string Url, Guid SubjectId = default);

    private sealed record RunWithItsBrief(Guid Id, string Brief);
}
