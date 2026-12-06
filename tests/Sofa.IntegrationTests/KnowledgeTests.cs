using System.Net;
using System.Net.Http.Json;

namespace Sofa.IntegrationTests;

public class KnowledgeTests(SofaApp sofa)
{
    private const string Knows = "acme/knows";
    private const string Glossary = "## Language\n\n**Item**:\nA thing on the list.\n_Avoid_: entry, row\n\n**Filter**:\nWhat narrows the list.\n_Avoid_: query\n";
    private const string TheList = "# The list keeps its filters in the address\n\nA filter is part of the address, so a link keeps it.\n";
    private const string SavedFilters = "# Saved filters live in the browser's storage\n\nA saved filter stays on the device that saved it.\n";

    private static readonly Dictionary<string, string> Seeded = new()
    {
        ["CONTEXT.md"] = Glossary,
        ["docs/adr/0001-the-list-keeps-its-filters-in-the-address.md"] = TheList,
        ["docs/adr/README.md"] = "# Decisions\n",
        ["src/index.js"] = "console.log('the list');\n",
    };

    private readonly TestRuns _runs = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Run_reads_the_Projects_glossary_and_decisions_at_the_main_branchs_head_and_again_once_a_push_moves_it()
    {
        var (eli, eliId) = await UserWithARunnerAsync(FakeGitHub.Eli);
        var first = sofa.GitHub.CommitToMain(Knows, Seeded);
        var project = await ProjectKeepingKnowledgeAsync("KNOWS", new { keeps = true });

        var reading = await _runs.StartAsync(eliId, "Spec", "STUB: read knowledge STUB: read decision 1 STUB: read decision 9", projectKey: "KNOWS");
        await _runs.UntilAsync(eli, reading, run => run.State == "Finished");
        var read = Results(await _runs.WholeTranscriptAsync(eli, reading));
        var glossaryReadsAtTheFirstHead = sofa.GitHub.ContentsRead.Count(c => c.Repository == Knows && c.Path == "CONTEXT.md" && c.Commit == first);

        var second = sofa.GitHub.CommitToMain(Knows, new Dictionary<string, string>(Seeded)
        {
            ["docs/adr/0001-the-list-keeps-its-filters-in-the-address.md"] = TheList.Replace("\n\n", "\n\nSuperseded by ADR 0002.\n\n", StringComparison.Ordinal),
            ["docs/adr/0002-saved-filters-live-in-the-browsers-storage.md"] = SavedFilters,
        });
        await GitHubWebhooks.PushedAsync(sofa, Knows, "refs/heads/main", first, second, FakeGitHub.Eli.Login);
        await EventuallyAsync(async () => await PushesSeenAsync(project) == 1 ? true : (bool?)null);
        var rereading = await _runs.StartAsync(eliId, "Spec", "STUB: read knowledge STUB: read decision 2", projectKey: "KNOWS");
        await _runs.UntilAsync(eli, rereading, run => run.State == "Finished");
        var reread = Results(await _runs.WholeTranscriptAsync(eli, rereading));

        Assert.Contains(read, said => said.StartsWith($"The glossary, CONTEXT.md of {Knows} at the main branch's head ({first[..7]}):", StringComparison.Ordinal)
            && said.EndsWith(Glossary, StringComparison.Ordinal));
        Assert.Contains(read, said => said.Contains("- 0001: The list keeps its filters in the address\n\nRead one with read_decision", StringComparison.Ordinal));
        Assert.Contains(read, said => said.StartsWith("Decision 0001, docs/adr/0001-the-list-keeps-its-filters-in-the-address.md", StringComparison.Ordinal)
            && said.EndsWith(TheList, StringComparison.Ordinal));
        Assert.Contains(read, said => said.StartsWith("No decision numbered 0009 is in docs/adr/", StringComparison.Ordinal));
        Assert.Equal(1, glossaryReadsAtTheFirstHead);
        Assert.Contains(reread, said => said.Contains(
            "- 0001: The list keeps its filters in the address (superseded)\n- 0002: Saved filters live in the browser's storage", StringComparison.Ordinal));
        Assert.Contains(reread, said => said.StartsWith($"Decision 0002, docs/adr/0002-saved-filters-live-in-the-browsers-storage.md of {Knows} at the main branch's head ({second[..7]})",
            StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_Run_of_a_Project_keeping_no_Knowledge_is_told_so_by_each_tool()
    {
        var (fox, foxId) = await UserWithARunnerAsync(FakeGitHub.Fox);

        var runId = await _runs.StartAsync(foxId, "Spec", "STUB: read knowledge STUB: read decision 1");
        var run = await _runs.UntilAsync(fox, runId, r => r.State == "Finished");
        var transcript = await _runs.WholeTranscriptAsync(fox, runId);
        var offered = transcript.Single(entry => entry.Role == "System" && entry.Text?.StartsWith("stub_tools_offered: ", StringComparison.Ordinal) == true);

        Assert.Equal("specified", run.Outcome);
        Assert.Equal("stub_tools_offered: read_work_item, ask, finish, read_glossary, list_decisions, read_decision", offered.Text);
        Assert.Equal(3, Results(transcript).Count(said => said.Contains("keeps no Knowledge: no User has set its Knowledge binding", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task An_Admin_sets_a_Projects_Knowledge_in_a_Repository_its_Connection_reaches_and_turns_it_off_again()
    {
        var project = await ProjectKeepingKnowledgeAsync("KNOWSET", new { keeps = true, repository = "ACME/DEMO", decisionsFolder = "decisions", glossaryFile = "docs/GLOSSARY.md" });
        using var ada = await sofa.AdaSignedInAsync(Cancellation);

        using var unreachable = await SetKnowledgeAsync(ada, "KNOWSET", new { keeps = true, repository = "acme/nowhere" });
        using var off = await SetKnowledgeAsync(ada, "KNOWSET", new { keeps = false });
        var turnedOff = await off.Content.ReadFromJsonAsync<ProjectWithKnowledge>(Cancellation);
        await EventuallyAsync(async () => await KeepsAsync(project) == false ? true : (bool?)null);

        Assert.Equal(new Knowledge("acme/demo", "decisions/", "docs/GLOSSARY.md"), project.Knowledge);
        Assert.Equal(HttpStatusCode.BadRequest, unreachable.StatusCode);
        Assert.Contains("The Connection doesn't reach acme/nowhere.", await unreachable.Content.ReadAsStringAsync(Cancellation));
        Assert.Null(turnedOff!.Knowledge);
    }

    private async Task<(WebClientSignIn User, Guid UserId)> UserWithARunnerAsync(GitHubAccountOnFake account)
    {
        var (user, userId) = await _runs.UserOfTheirOwnAsync(account);
        await _runs.AddRunnerAsync(user, "api-key", new { name = $"{account.Name}'s key", apiKey = $"sk-ant-api03-{account.Login}", runsAtOnce = 2, forTheTeam = false });
        return (user, userId);
    }

    private async Task<ProjectWithKnowledge> ProjectKeepingKnowledgeAsync(string key, object knowledge)
    {
        var workspaceId = (await sofa.SetUp).FirstUser.WorkspaceId;
        await TestProjects.CreateAsync(sofa, key, key.ToLowerInvariant(), requestRepository: Knows, holdsAfterTriage: false, codeRepository: Knows);
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        await ProjectForRuns.RegisteredAsync(ada, workspaceId, key, Cancellation);
        using var set = await SetKnowledgeAsync(ada, key, knowledge);
        Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        var project = (await set.Content.ReadFromJsonAsync<ProjectWithKnowledge>(Cancellation))!;
        await EventuallyAsync(async () => await KeepsAsync(project) == true ? true : (bool?)null);
        return project;
    }

    private async Task<HttpResponseMessage> SetKnowledgeAsync(WebClientSignIn user, string key, object knowledge) =>
        await user.SendAsync(HttpMethod.Put, $"{await _runs.WorkspaceApiAsync()}/projects/{key}/knowledge", knowledge, Cancellation);

    private async Task<bool?> KeepsAsync(ProjectWithKnowledge project) =>
        await sofa.Database.ScalarAsync<long>("select count(*) from knowledge.bindings where project_id = @id", ("id", project.Id)) == 0
            ? null
            : await sofa.Database.ScalarAsync<bool>("select keeps from knowledge.bindings where project_id = @id", ("id", project.Id));

    private async Task<long> PushesSeenAsync(ProjectWithKnowledge project) =>
        await sofa.Database.ScalarAsync<long>("select pushes_seen from knowledge.bindings where project_id = @id", ("id", project.Id));

    private static List<string> Results(List<TestRuns.TranscriptEntry> transcript) =>
        [.. transcript.Where(entry => entry.ToolResult is not null).Select(entry => entry.ToolResult!)];

    private sealed record ProjectWithKnowledge(Guid Id, string Key, Knowledge? Knowledge);

    private sealed record Knowledge(string Repository, string DecisionsFolder, string GlossaryFile);
}
