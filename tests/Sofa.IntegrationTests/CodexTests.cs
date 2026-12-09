namespace Sofa.IntegrationTests;

public class CodexTests(SofaApp sofa)
{
    private readonly TestRuns _runs = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Codex_Run_reaches_OpenAI_only_through_its_forwarder_which_refuses_another_Runs_bearer_and_holds_the_key_itself()
    {
        var (xu, xuId) = await _runs.UserOfNoTeamAsync(FakeGitHub.Xu);
        var key = $"sk-proj-xu-{Guid.NewGuid():N}";
        await _runs.AddRunnerAsync(xu, "api-key", new { name = "Xu's OpenAI key", apiKey = key, forTheTeam = false, vendor = "OpenAI" });

        var runId = await _runs.StartAsync(xuId, "Triage", "STUB: forward STUB: tell its secrets STUB: probe relay:api.openai.com");
        await _runs.UntilAsync(xu, runId, r => r.State == "Finished");
        var said = (await _runs.WholeTranscriptAsync(xu, runId)).Select(entry => entry.Text).OfType<string>().ToList();

        Assert.Contains($"forwarded with its own secret: 200 {FakeOpenAI.Answer}", said);
        Assert.Contains(said, text => text.StartsWith("forwarded with another Run's secret: 401", StringComparison.Ordinal));
        Assert.Contains(said, text => text.StartsWith("forwarded elsewhere: 404", StringComparison.Ordinal));
        Assert.Contains("variables holding an API key: none", said);
        Assert.Contains(said, text => text.StartsWith("probe relay:api.openai.com: failed", StringComparison.Ordinal));
        Assert.Equal([("/v1/responses", $"Bearer {key}")], sofa.OpenAI.Requests.Where(request => request.Authorization?.Contains(key, StringComparison.Ordinal) == true));
        Assert.DoesNotContain(said, text => text.Contains(key, StringComparison.Ordinal));
        await Eventually.EventuallyAsync(async () =>
            (await Docker.RunAsync(["ps", "--all", "--quiet", "--filter", $"name=sofa-forwarder-{runId}"], Cancellation)).Output.Trim() == "" ? true : (bool?)null);
    }

    [Fact]
    public async Task A_Codex_Run_in_a_Sandbox_that_pushes_nothing_finds_its_clone_read_only_and_Implements_writable()
    {
        var (yeo, yeoId) = await _runs.UserOfNoTeamAsync(FakeGitHub.Yeo);
        await _runs.AddRunnerAsync(yeo, "api-key", new { name = "Yeo's OpenAI key", apiKey = $"sk-proj-yeo-{Guid.NewGuid():N}", forTheTeam = false, vendor = "OpenAI" });

        var reading = await _runs.StartAsync(yeoId, "Triage", "STUB: write the clone");
        var implementing = await _runs.StartAsync(yeoId, "Implement", "STUB: write the clone");
        await _runs.UntilAsync(yeo, reading, r => r.State == "Finished");
        await _runs.UntilAsync(yeo, implementing, r => r.State == "Finished");
        var readingSaid = (await _runs.WholeTranscriptAsync(yeo, reading)).Select(entry => entry.Text).OfType<string>().ToList();
        var implementingSaid = (await _runs.WholeTranscriptAsync(yeo, implementing)).Select(entry => entry.Text).OfType<string>().ToList();

        Assert.Contains("write to the clone /work/demo: refused (EACCES)", readingSaid);
        Assert.Contains("write to the clone /work/demo: written", implementingSaid);
        Assert.DoesNotContain(readingSaid, text => text.Contains("as uid 0,", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_Codex_Transcript_is_read_as_the_same_entries_as_Claude_Codes()
    {
        var (zia, ziaId) = await _runs.UserOfNoTeamAsync(FakeGitHub.Zia);
        await _runs.AddRunnerAsync(zia, "api-key", new { name = "Zia's Anthropic key", apiKey = $"sk-ant-api03-zia-{Guid.NewGuid():N}", forTheTeam = false });
        var onClaudeCode = await _runs.StartAsync(ziaId, "Triage");
        await _runs.UntilAsync(zia, onClaudeCode, r => r.State == "Finished");
        await _runs.AddRunnerAsync(zia, "api-key", new { name = "Zia's OpenAI key", apiKey = $"sk-proj-zia-{Guid.NewGuid():N}", forTheTeam = false, vendor = "OpenAI" });
        await ProjectForRuns.CreateAsync(sofa, "OPENAI", Cancellation);
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var reordered = await ada.SendAsync(HttpMethod.Put, $"{await _runs.WorkspaceApiAsync()}/projects/OPENAI/vendor-order",
            new { order = new[] { "OpenAI" } }, Cancellation);
        reordered.EnsureSuccessStatusCode();

        var onCodex = await _runs.StartAsync(ziaId, "Triage", projectKey: "OPENAI");
        var run = await _runs.UntilAsync(zia, onCodex, r => r.State == "Finished");
        var claudeCodes = await _runs.WholeTranscriptAsync(zia, onClaudeCode);
        var codexs = await _runs.WholeTranscriptAsync(zia, onCodex);

        Assert.Equal("OpenAI", run.Vendor);
        Assert.Equal(ToolCallsOf(claudeCodes), ToolCallsOf(codexs));
        Assert.All(codexs.Where(entry => entry.ToolName is not null), call => Assert.True(call.ToolResultLine is not null && call.ToolResult is { Length: > 0 }));
        Assert.Equal(("System", "System"), (codexs[0].Role, codexs[^1].Role));
        Assert.StartsWith("Codex started on gpt-6.1-terra. Tools allowed: mcp__sofa__read_work_item,", codexs[0].Text);
        Assert.Equal("Ended: completed.", codexs[^1].Text);
        Assert.Contains(codexs, entry => entry is { Role: "Assistant", Text: not null } && entry.Text.StartsWith("Read the Brief", StringComparison.Ordinal));
    }

    private static List<(string Role, string? ToolName, string? Input)> ToolCallsOf(List<TestRuns.TranscriptEntry> transcript) =>
        transcript
            .Where(entry => entry.ToolName?.StartsWith("mcp__sofa__", StringComparison.Ordinal) == true)
            .Select(entry => (entry.Role, entry.ToolName, entry.ToolName == "mcp__sofa__read_work_item" ? entry.ToolInput?.GetRawText() : null))
            .ToList();
}
