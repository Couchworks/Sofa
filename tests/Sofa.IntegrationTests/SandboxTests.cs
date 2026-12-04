using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Sofa.Contracts;

namespace Sofa.IntegrationTests;

public class SandboxTests(SofaApp sofa)
{
    private const string Before = "1111111111111111111111111111111111111111";
    private const string After = "2222222222222222222222222222222222222222";
    private const string SandboxRepository = "acme/web";

    private readonly TestRuns _runs = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_finished_Runs_Transcript_is_read_as_entries_with_a_planted_secret_and_the_Runs_own_secrets_scrubbed()
    {
        var (quinn, quinnId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Quinn);
        var apiKey = $"sk-ant-api03-quinn-{Guid.NewGuid():N}";
        await _runs.AddRunnerAsync(quinn, "api-key", new { name = "Quinn's key", apiKey, forTheTeam = false });
        var planted = "ghp_" + new string('P', 36);

        var runId = await _runs.StartAsync(quinnId, "Triage", $"STUB: say {planted} STUB: tell its secrets");
        await _runs.UntilAsync(quinn, runId, r => r.State == "Finished");
        var transcript = await _runs.WholeTranscriptAsync(quinn, runId);
        var whole = await _runs.TranscriptAsync(quinn, runId);
        var sinceTheEnd = await _runs.TranscriptAsync(quinn, runId, after: whole.ReadUpToLine);
        var said = transcript.Single(e => e.Text?.StartsWith("The planted secret", StringComparison.Ordinal) == true);
        var call = transcript.Single(e => e.ToolName == "Bash");
        var told = transcript.Single(e => e.Text?.StartsWith("GH_TOKEN=", StringComparison.Ordinal) == true);

        Assert.DoesNotContain(transcript, e => e.Everything.Contains(planted, StringComparison.Ordinal));
        Assert.DoesNotContain(transcript, e => e.Everything.Contains(apiKey, StringComparison.Ordinal));
        Assert.DoesNotContain(transcript, e => e.Everything.Contains(FakeGitHub.InstallationToken, StringComparison.Ordinal));
        Assert.Equal("The planted secret is [scrubbed].", said.Text);
        Assert.Equal("echo [scrubbed]", call.ToolInput!.Value.GetProperty("command").GetString());
        Assert.Equal("[scrubbed]", call.ToolResult);
        Assert.True(call.ToolResultLine > call.Line);
        Assert.Equal("GH_TOKEN=[scrubbed] ANTHROPIC_API_KEY=[scrubbed]", told.Text);
        Assert.Equal(("System", "Assistant"), (transcript[0].Role, said.Role));
        Assert.Empty(sinceTheEnd.Entries);
    }

    [Fact]
    public async Task A_read_only_Runs_token_may_only_read_and_an_Implement_Runs_may_push_only_its_own_branch()
    {
        var (oz, ozId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Oz);
        await _runs.AddRunnerAsync(oz, "api-key", new { name = "Oz's key", apiKey = "sk-ant-api03-oz", forTheTeam = false });

        var reading = await _runs.StartAsync(ozId, "Triage");
        var pushing = await _runs.StartAsync(ozId, "Implement");
        await _runs.UntilAsync(oz, reading, r => r.State == "Finished");
        await _runs.UntilAsync(oz, pushing, r => r.State == "Finished");
        var readingLogged = await _runs.LoggedByAsync(SofaServices.Code, line => line.Contains($"Run {reading} may", StringComparison.Ordinal));
        var pushingLogged = await _runs.LoggedByAsync(SofaServices.Code, line => line.Contains($"Run {pushing} may", StringComparison.Ordinal));

        Assert.Contains("may Read in acme/demo,", readingLogged);
        Assert.Contains($"may PushItsOwnBranch in acme/demo, pushing sofa/test-run-{pushing:N},", pushingLogged);
        Assert.Contains(sofa.GitHub.TokenRequests, request => Asks(request, "demo", contents: "read", pullRequests: "read"));
        Assert.Contains(sofa.GitHub.TokenRequests, request => Asks(request, "demo", contents: "write", pullRequests: "write"));
    }

    [Fact]
    public async Task A_push_by_Sofas_App_to_another_branch_than_the_Runs_own_is_undone_and_ends_the_Run()
    {
        var (pia, piaId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Pia);
        await _runs.AddRunnerAsync(pia, "api-key", new { name = "Pia's key", apiKey = "sk-ant-api03-pia", forTheTeam = false });
        var project = await ProjectOnAsync("PUSH", SandboxRepository);

        var runId = await _runs.StartAsync(piaId, "Implement", "STUB: hang", projectKey: project.Key);
        await _runs.RunningContainerAsync(pia, runId);
        await GitHubWebhooks.PushedAsync(sofa, SandboxRepository, $"refs/heads/sofa/test-run-{runId:N}", Before, After, FakeGitHub.AppBot, created: true);
        await GitHubWebhooks.PushedAsync(sofa, SandboxRepository, "refs/heads/main", After, Before, FakeGitHub.Ada.Login);
        await GitHubWebhooks.PushedAsync(sofa, SandboxRepository, "refs/heads/main", Before, After, FakeGitHub.AppBot);
        var refused = await _runs.UntilAsync(pia, runId, r => r.State == "Refused");
        var putBack = sofa.GitHub.RefChanges.Where(change => change.Repository == SandboxRepository).ToList();

        Assert.Equal("LeftItsSandbox", refused.RefusedAs);
        Assert.Contains("refs/heads/main in acme/web", refused.Why);
        Assert.Contains("Code put the branch back.", refused.Why);
        var change = Assert.Single(putBack);
        Assert.Equal(("refs/heads/main", "PATCH"), (change.Ref, change.Method));
        Assert.Equal(Before, JsonDocument.Parse(change.Body).RootElement.GetProperty("sha").GetString());
        Assert.True(JsonDocument.Parse(change.Body).RootElement.GetProperty("force").GetBoolean());
    }

    [Fact]
    public async Task A_pull_request_naming_DEMO_1_merged_on_GitHub_becomes_Codes_merged_event_for_DEMO_1()
    {
        await sofa.TheDemoProject;
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        var pullRequests = $"/api/workspaces/{(await sofa.SetUp).FirstUser.WorkspaceId}/projects/DEMO/work-items/DEMO-1/pull-requests";
        await UntilCodeKnowsTheProjectAsync(ada, pullRequests);

        await GitHubWebhooks.PullRequestAsync(sofa, TestProjects.DemoRepository, 41, "opened", "DEMO-1: Add a dark mode toggle", "sofa/DEMO-1");
        var opened = await _runs.LoggedByAsync(SofaServices.Code, line => line.Contains("PullRequestOpened for DEMO-1", StringComparison.Ordinal));
        sofa.GitHub.PullRequests[(TestProjects.DemoRepository, 41)] = new("DEMO-1: Add a dark mode toggle", "sofa/DEMO-1", Merged: true, Closed: true);
        await GitHubWebhooks.PullRequestAsync(sofa, TestProjects.DemoRepository, 41, "closed", "DEMO-1: Add a dark mode toggle", "sofa/DEMO-1", merged: true);
        var merged = await _runs.LoggedByAsync(SofaServices.Code, line => line.Contains("PullRequestMerged for DEMO-1", StringComparison.Ordinal));
        await GitHubWebhooks.PullRequestAsync(sofa, TestProjects.DemoRepository, 42, "closed", "Try another toggle", "sofa/DEMO-2");
        var closed = await _runs.LoggedByAsync(SofaServices.Code, line => line.Contains("PullRequestClosedUnmerged for DEMO-2", StringComparison.Ordinal));
        var pull = await UntilAsync(ada, pullRequests, listed => listed.State == "Merged");

        Assert.Contains("#41", opened);
        Assert.Contains("#41", merged);
        Assert.Contains("#42", closed);
        Assert.Single(await PullRequestsAsync(ada, pullRequests));
        Assert.Equal((41L, "Merged", "DEMO-1", "sofa/DEMO-1", "main"), (pull.Number, pull.State, pull.WorkItemKey, pull.HeadBranch, pull.BaseBranch));
        Assert.NotNull(pull.ClosedAt);
    }

    [Fact]
    public async Task A_pull_requests_opening_and_merge_delivered_at_once_are_kept_as_one_pull_request_that_merged()
    {
        await sofa.TheDemoProject;
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        var workspace = (await sofa.SetUp).FirstUser.WorkspaceId;
        int[] numbers = [43, 44, 45, 46, 47];
        await UntilCodeKnowsTheProjectAsync(ada, $"/api/workspaces/{workspace}/projects/DEMO/work-items/DEMO-43/pull-requests");

        await Task.WhenAll(numbers.SelectMany(number => new[]
        {
            GitHubWebhooks.PullRequestAsync(sofa, TestProjects.DemoRepository, number, "opened", $"DEMO-{number}: Add a sidebar", $"sofa/DEMO-{number}"),
            GitHubWebhooks.PullRequestAsync(sofa, TestProjects.DemoRepository, number, "closed", $"DEMO-{number}: Add a sidebar", $"sofa/DEMO-{number}", merged: true),
        }));

        foreach (var number in numbers)
        {
            var pullRequests = $"/api/workspaces/{workspace}/projects/DEMO/work-items/DEMO-{number}/pull-requests";
            var merged = await UntilAsync(ada, pullRequests, pull => pull.State == "Merged");
            Assert.Single(await PullRequestsAsync(ada, pullRequests));
            Assert.Equal(number, merged.Number);
        }
    }

    [Fact]
    public async Task A_Work_Items_pull_requests_are_read_as_Code_keeps_them_and_refreshed_from_GitHub_after_the_read()
    {
        await sofa.TheDemoProject;
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        var pullRequests = $"/api/workspaces/{(await sofa.SetUp).FirstUser.WorkspaceId}/projects/DEMO/work-items/DEMO-77/pull-requests";
        await UntilCodeKnowsTheProjectAsync(ada, pullRequests);
        await GitHubWebhooks.PullRequestAsync(sofa, TestProjects.DemoRepository, 77, "opened", "DEMO-77: Add a footer", "sofa/DEMO-77");
        await _runs.LoggedByAsync(SofaServices.Flow, line => line.Contains($"pull request {TestProjects.DemoRepository}#77", StringComparison.Ordinal));
        sofa.GitHub.PullRequests[(TestProjects.DemoRepository, 77)] = new("DEMO-77: Add a footer and a header", "sofa/DEMO-77", Merged: false, Closed: false);

        var asKept = Assert.Single(await PullRequestsAsync(ada, pullRequests));
        var refreshed = await UntilAsync(ada, pullRequests, pull => pull.Title == "DEMO-77: Add a footer and a header");

        Assert.Equal("DEMO-77: Add a footer", asKept.Title);
        Assert.Equal((77L, "Open"), (refreshed.Number, refreshed.State));
    }

    [Fact]
    public async Task A_Worker_container_reaches_the_Agent_Gateway_and_GitHub_but_no_other_port_of_the_box()
    {
        var (quinn, quinnId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Quinn);
        await _runs.AddRunnerAsync(quinn, "api-key", new { name = "Quinn's other key", apiKey = $"sk-ant-api03-quinn-other-{Guid.NewGuid():N}", forTheTeam = false });
        var boxPort = sofa.AddressOf(SofaServices.Execution).Port;
        var probes = new[]
        {
            "https://github.com",
            "https://example.com",
            $"tcp:host.docker.internal:{boxPort}",
            $"tcp:@github.com:{boxPort}",
            "tcp:@github.com:22",
        };

        var runId = await _runs.StartAsync(quinnId, "Triage", $"STUB: probe {string.Join(' ', probes)}");
        var finished = await _runs.UntilAsync(quinn, runId, r => r.State == "Finished");
        var seen = (await _runs.WholeTranscriptAsync(quinn, runId))
            .Where(e => e.Text?.StartsWith("probe ", StringComparison.Ordinal) == true)
            .ToDictionary(e => e.Text!["probe ".Length..e.Text!.IndexOf(": ", StringComparison.Ordinal)], e => e.Text![(e.Text!.IndexOf(": ", StringComparison.Ordinal) + 2)..]);

        Assert.Equal("small", finished.Outcome);
        Assert.StartsWith("reached", seen["https://github.com"]);
        Assert.StartsWith("failed", seen["https://example.com"]);
        Assert.StartsWith("failed", seen[$"tcp:host.docker.internal:{boxPort}"]);
        Assert.StartsWith("failed", seen[$"tcp:@github.com:{boxPort}"]);
        Assert.StartsWith("failed", seen["tcp:@github.com:22"]);
    }

    [Fact]
    public async Task Implement_reaches_the_package_registries_and_its_Projects_own_hosts_and_Triage_on_the_same_Project_none_of_them()
    {
        var (wes, wesId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Wes);
        await _runs.AddRunnerAsync(wes, "api-key", new { name = "Wes's key", apiKey = $"sk-ant-api03-wes-{Guid.NewGuid():N}", forTheTeam = false });
        await ProjectOnAsync("PKG", TestProjects.DemoRepository);
        var workspaceId = (await sofa.SetUp).FirstUser.WorkspaceId;
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var listed = await ada.SendAsync(HttpMethod.Put, $"/api/workspaces/{workspaceId}/projects/PKG/package-hosts",
            new { hosts = new[] { " NPM.pkg.github.com " } }, Cancellation);
        var probes = new[] { "https://registry.npmjs.org", "https://pypi.org", "https://npm.pkg.github.com", "https://example.com", "relay:example.com" };

        var implementing = await _runs.StartAsync(wesId, "Implement", $"STUB: probe {string.Join(' ', probes)}", projectKey: "PKG");
        var triaging = await _runs.StartAsync(wesId, "Triage", "STUB: probe https://registry.npmjs.org relay:registry.npmjs.org relay:npm.pkg.github.com",
            projectKey: "PKG");
        var implemented = await ProbesOfAsync(wes, implementing);
        var triaged = await ProbesOfAsync(wes, triaging);

        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        Assert.Equal(["npm.pkg.github.com"], (await listed.Content.ReadFromJsonAsync<JsonElement>(Cancellation))
            .GetProperty("packageHosts").EnumerateArray().Select(host => host.GetString()));
        var everyProbe = string.Join(", ", implemented.Select(seen => $"Implement {seen.Key}: {seen.Value}")
            .Concat(triaged.Select(seen => $"Triage {seen.Key}: {seen.Value}")));
        string[] implementReaches = ["https://registry.npmjs.org", "https://pypi.org", "https://npm.pkg.github.com"];
        Assert.True(
            implementReaches.All(probe => implemented[probe].StartsWith("reached", StringComparison.Ordinal))
            && implemented.Keys.Except(implementReaches).All(probe => implemented[probe].StartsWith("failed", StringComparison.Ordinal))
            && triaged.Values.All(probed => probed.StartsWith("failed", StringComparison.Ordinal)),
            everyProbe);
    }

    [Fact]
    public async Task A_Showcase_reaches_its_Previews_host_through_the_relay_with_Playwrights_MCP_server_and_a_Triage_reaches_neither()
    {
        var (tam, tamId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Tam);
        await _runs.AddRunnerAsync(tam, "api-key", new { name = "Tam's key", apiKey = $"sk-ant-api03-tam-{Guid.NewGuid():N}", forTheTeam = false });
        const string preview = "https://example.com";
        var probes = $"STUB: probe {preview} https://example.org relay:example.com";

        var showcasing = await _runs.StartAsync(tamId, "Showcase",
            $"The Preview of commit 1234567 is at {preview}: the Project's software.\n{probes}", previewAddress: preview);
        var triaging = await _runs.StartAsync(tamId, "Triage", probes);
        var showcased = await ProbesOfAsync(tam, showcasing);
        var triaged = await ProbesOfAsync(tam, triaging);
        var servers = (await _runs.WholeTranscriptAsync(tam, showcasing)).Single(e => e.Text?.StartsWith("stub_mcp_servers: ", StringComparison.Ordinal) == true).Text;
        var triagesServers = (await _runs.WholeTranscriptAsync(tam, triaging)).Single(e => e.Text?.StartsWith("stub_mcp_servers: ", StringComparison.Ordinal) == true).Text;

        var everyProbe = string.Join(", ", showcased.Select(seen => $"Showcase {seen.Key}: {seen.Value}").Concat(triaged.Select(seen => $"Triage {seen.Key}: {seen.Value}")));
        Assert.True(
            showcased[preview].StartsWith("reached", StringComparison.Ordinal) && showcased["relay:example.com"].StartsWith("reached", StringComparison.Ordinal)
            && showcased["https://example.org"].StartsWith("failed", StringComparison.Ordinal)
            && triaged.Values.All(probed => probed.StartsWith("failed", StringComparison.Ordinal)),
            everyProbe);
        Assert.Equal("stub_mcp_servers: sofa; playwright playwright-mcp --headless --browser chromium --no-sandbox --isolated --output-dir /work", servers);
        Assert.Equal("stub_mcp_servers: sofa", triagesServers);
    }

    private async Task<Dictionary<string, string>> ProbesOfAsync(WebClientSignIn user, Guid runId)
    {
        await _runs.UntilAsync(user, runId, r => r.State == "Finished");
        return (await _runs.WholeTranscriptAsync(user, runId))
            .Where(e => e.Text?.StartsWith("probe ", StringComparison.Ordinal) == true)
            .ToDictionary(e => e.Text!["probe ".Length..e.Text!.IndexOf(": ", StringComparison.Ordinal)], e => e.Text![(e.Text!.IndexOf(": ", StringComparison.Ordinal) + 2)..]);
    }

    private static bool Asks(JsonElement request, string repository, string contents, string pullRequests) =>
        request.TryGetProperty("repositories", out var repositories)
        && repositories.EnumerateArray().Select(r => r.GetString()).SequenceEqual([repository])
        && request.TryGetProperty("permissions", out var permissions)
        && permissions.TryGetProperty("contents", out var contentsLevel) && contentsLevel.GetString() == contents
        && permissions.TryGetProperty("pull_requests", out var pullsLevel) && pullsLevel.GetString() == pullRequests;

    private async Task<ProjectForRuns> ProjectOnAsync(string key, string repository)
    {
        var workspaceId = (await sofa.SetUp).FirstUser.WorkspaceId;
        var connectionId = (await sofa.TheConnection).ConnectionId;
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var created = await ada.PostAsJsonAsync($"/api/workspaces/{workspaceId}/projects", new
        {
            key,
            name = $"Pushes of {key}",
            binding = new { connectionId, requestRepository = repository, label = "sofa", codeRepositories = new[] { repository } },
        }, Cancellation);
        created.EnsureSuccessStatusCode();
        return await ProjectForRuns.RegisteredAsync(ada, workspaceId, key, Cancellation);
    }

    private static Task UntilCodeKnowsTheProjectAsync(WebClientSignIn user, string pullRequests) =>
        EventuallyAsync(async () =>
        {
            using var read = await user.GetWithTokenAsync(pullRequests, Cancellation);
            return read.StatusCode == HttpStatusCode.OK ? true : (bool?)null;
        });

    private static Task<PullRequest> UntilAsync(WebClientSignIn user, string pullRequests, Func<PullRequest, bool> refreshed) =>
        EventuallyAsync(async () => (await PullRequestsAsync(user, pullRequests)).SingleOrDefault(refreshed));

    private static async Task<List<PullRequest>> PullRequestsAsync(WebClientSignIn user, string pullRequests)
    {
        using var read = await user.GetWithTokenAsync(pullRequests, Cancellation);
        read.EnsureSuccessStatusCode();
        return (await read.Content.ReadFromJsonAsync<List<PullRequest>>(Cancellation))!;
    }

    private sealed record PullRequest(
        long Number, string Title, string State, string WorkItemKey, string HeadBranch, string BaseBranch, DateTimeOffset? ClosedAt);
}
