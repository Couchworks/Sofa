using System.Net;

namespace Sofa.IntegrationTests;

public class CodexUsageTests(SofaApp sofa)
{
    private const decimal TheStubsTokensOnGpt61Terra = (400 * 1.00m + 800 * 0.05m + 300 * 5.00m) / 1_000_000;

    private readonly TestRuns _runs = new(sofa);
    private readonly TestUsage _usage = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Codex_Run_is_given_the_turns_and_duration_Execution_counted_and_a_cost_from_the_price_table_and_counts_by_vendor_and_model()
    {
        var (dax, daxId) = await _runs.UserOfNoTeamAsync(FakeGitHub.Dax);
        await _runs.AddRunnerAsync(dax, "api-key",
            new { name = "Dax's OpenAI key", apiKey = $"sk-proj-dax-{Guid.NewGuid():N}", forTheTeam = false, vendor = "OpenAI" });

        var run = await _runs.UntilAsync(dax, await _runs.StartAsync(daxId, "Triage"), r => r is { State: "Finished", Figures: not null });
        var day = TestUsage.DayOf(run.EndedAt!.Value);
        var byVendor = await _usage.UntilAsync(dax, day, "Vendor", usage => usage.Rows.Any(row => row.Name == "OpenAI"));
        var byModel = await _usage.ReadAsync(dax, day, day, "Model");

        Assert.Equal((3, false, TheStubsTokensOnGpt61Terra, false), (run.Figures!.Turns, run.Figures.AtApiPrices, run.Figures.Cost, run.Figures.Unpriced));
        Assert.InRange(run.Figures.DurationMs, 1, 60_000);
        Assert.Equal([new TestRuns.ModelTokens("gpt-6.1-terra", 400, 300, 800, 0)], run.Figures.Models);
        Assert.Contains(byVendor.Rows, row => row is { Id: null, Name: "OpenAI" } && row.Figures.Runs >= 1 && row.Figures.Cost >= TheStubsTokensOnGpt61Terra);
        Assert.Contains(byModel.Rows, row => row is { Id: null, Name: "gpt-6.1-terra" } && row.Figures.Runs >= 1);
        Assert.Equal(byVendor.Total.Runs, byVendor.Rows.Sum(row => row.Figures.Runs));
    }

    [Fact]
    public async Task A_Run_of_a_model_missing_from_the_price_table_keeps_its_tokens_and_counts_no_cost()
    {
        var (emi, emiId) = await _runs.UserOfNoTeamAsync(FakeGitHub.Emi);
        await _runs.AddRunnerAsync(emi, "api-key",
            new { name = "Emi's OpenAI key", apiKey = $"sk-proj-emi-{Guid.NewGuid():N}", forTheTeam = false, vendor = "OpenAI" });
        var project = await ProjectForRuns.CreateAsync(sofa, "NOPRICE", Cancellation);
        var triager = project.Cast("Triager");
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var medium = await ada.SendAsync(HttpMethod.Put, $"{await _runs.WorkspaceApiAsync()}/projects/NOPRICE/agents/{triager.Id}",
            new { role = "Triager", instructions = "Triage it.", level = "Medium", pinnedVendor = "OpenAI" }, Cancellation);
        using var unpriced = await ada.SendAsync(HttpMethod.Put, $"{await _runs.WorkspaceApiAsync()}/level-mapping/OpenAI/Medium",
            new { model = "gpt-6.9-nova", reasoningEffort = "Medium" }, Cancellation);

        var run = await _runs.UntilAsync(emi, await _runs.StartAsync(emiId, "Triage", projectKey: "NOPRICE"), r => r is { State: "Finished", Figures: not null });
        var byModel = await _usage.UntilAsync(emi, TestUsage.DayOf(run.EndedAt!.Value), "Model", usage => usage.Rows.Any(row => row.Name == "gpt-6.9-nova"));

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (medium.StatusCode, unpriced.StatusCode));
        Assert.Equal(("gpt-6.9-nova", 0m, true), (run.Model, run.Figures!.Cost, run.Figures.Unpriced));
        Assert.Equal([new TestRuns.ModelTokens("gpt-6.9-nova", 400, 300, 800, 0)], run.Figures.Models);
        Assert.Equal(new TestUsage.Figures(1, 0, run.Figures.DurationMs, 400, 300, 800, 0, 0m, 0, 0, RunsWithoutPrice: 1),
            byModel.Rows.Single(row => row.Name == "gpt-6.9-nova").Figures);
    }
}
