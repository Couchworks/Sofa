using System.Net;
using System.Net.Http.Json;
using Sofa.Contracts;

namespace Sofa.IntegrationTests;

public class VendorTests(SofaApp sofa)
{
    private readonly TestRuns _runs = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_unpinned_Run_takes_the_Projects_second_vendor_when_its_User_has_no_Runner_of_the_first_and_keeps_the_model_it_got()
    {
        var (vin, vinId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Vin);
        var runner = await StubRunnerAsync(vinId, "Vin's ChatGPT", "OpenAI");
        await StubWorker.SignInOnTheVolumeAsync(runner.WorkerVolume!, Cancellation);

        var runId = await _runs.StartAsync(vinId, "Triage");
        var run = await _runs.UntilAsync(vin, runId, r => r.State == "Finished");
        var start = string.Join('\n', (await _runs.WholeTranscriptAsync(vin, runId)).Select(entry => entry.Everything));

        Assert.Equal(runner.Id, run.RunnerId);
        Assert.Equal(("Easy", null, "OpenAI", "gpt-6.1-terra", "Low"), (run.Level, run.PinnedVendor, run.Vendor, run.Model, run.ReasoningEffort));
        Assert.Contains("started on gpt-6.1-terra.", start);
    }

    [Fact]
    public async Task A_Run_pinned_to_OpenAI_waits_for_an_OpenAI_Runner_saying_so_though_its_User_has_an_Anthropic_one()
    {
        var (wyn, wynId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Wyn);
        await _runs.AddRunnerAsync(wyn, "api-key", new { name = "Wyn's key", apiKey = "sk-ant-api03-wyn", forTheTeam = false });
        var project = await ProjectForRuns.CreateAsync(sofa, "PINNED", Cancellation);
        var triager = project.Cast("Triager");
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var pinned = await ada.SendAsync(HttpMethod.Put, $"{await _runs.WorkspaceApiAsync()}/projects/PINNED/agents/{triager.Id}",
            new { role = "Triager", instructions = "Triage it.", level = "Easy", pinnedVendor = "OpenAI" }, Cancellation);
        pinned.EnsureSuccessStatusCode();

        var runId = await _runs.StartAsync(wynId, "Triage", projectKey: "PINNED");
        var run = await _runs.UntilAsync(wyn, runId, r => r.Why is not null);

        Assert.Equal(("Waiting", "OpenAI", null, null), (run.State, run.PinnedVendor, run.Vendor, run.Model));
        Assert.Equal(
            "It is pinned to OpenAI, and its delegating User has no OpenAI Runner of their own, and no Team of theirs has one either.",
            run.Why);
    }

    [Fact]
    public async Task Every_User_reads_the_Workspaces_mapping_and_only_an_Admin_changes_it()
    {
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var bea = await sofa.BeaSignedInAsync(Cancellation);
        var mappingApi = $"{await _runs.WorkspaceApiAsync()}/level-mapping";

        var seenByBea = await MappingAsync(bea);
        using var byBea = await bea.SendAsync(HttpMethod.Put, $"{mappingApi}/OpenAI/Hard", new { model = "gpt-6.2-astra", reasoningEffort = "High" }, Cancellation);
        using var noModel = await ada.SendAsync(HttpMethod.Put, $"{mappingApi}/Anthropic/Hard", new { model = "gpt-6.2-astra" }, Cancellation);
        using var raised = await ada.SendAsync(HttpMethod.Put, $"{mappingApi}/OpenAI/Hard", new { model = "gpt-6.2-astra", reasoningEffort = "High" }, Cancellation);
        var afterwards = await MappingAsync(bea);

        Assert.Contains(new MappedModel("Anthropic", "Hard", "opus", null), seenByBea);
        Assert.Contains(new MappedModel("OpenAI", "Easy", "gpt-6.1-terra", "Low"), seenByBea);
        Assert.Equal(HttpStatusCode.Forbidden, byBea.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noModel.StatusCode);
        Assert.Equal(HttpStatusCode.OK, raised.StatusCode);
        Assert.Contains(new MappedModel("OpenAI", "Hard", "gpt-6.2-astra", "High"), afterwards);
        Assert.Contains(new MappedModel("Anthropic", "Hard", "opus", null), afterwards);
    }

    private async Task<TestRuns.Runner> StubRunnerAsync(Guid userId, string name, string vendor)
    {
        using var execution = sofa.CreateHttpClient(SofaServices.Execution);
        using var added = await execution.PostAsJsonAsync("/diagnostics/stub-runners",
            new { workspaceId = (await sofa.SetUp).FirstUser.WorkspaceId, userId, name, vendor }, Cancellation);
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        var runner = (await added.Content.ReadFromJsonAsync<TestRuns.Runner>(Cancellation))!;
        StubWorker.WillMake(runner.WorkerVolume!);
        return runner;
    }

    private async Task<List<MappedModel>> MappingAsync(WebClientSignIn user)
    {
        using var read = await user.GetWithTokenAsync($"{await _runs.WorkspaceApiAsync()}/level-mapping", Cancellation);
        read.EnsureSuccessStatusCode();
        return (await read.Content.ReadFromJsonAsync<List<MappedModel>>(Cancellation))!;
    }

    private sealed record MappedModel(string Vendor, string Level, string Model, string? ReasoningEffort);
}
