using System.Net;
using System.Text.Json;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class SynthesisTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;

    private readonly TestRuns _runs = new(sofa);
    private readonly TestFlows _flows = new(sofa);
    private readonly TestPanels _panels = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Full_Requests_Plan_runs_its_three_Planners_at_once_on_a_Runner_running_three_before_the_Leads_Synthesis()
    {
        var (yan, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Yan, "Yan's key", runsAtOnce: 3);

        var (panel, synthesis, _) = await _panels.PlannedByAPanelAsync(yan, FakeGitHub.Yan, "PANEL", "sofa-panel", 160);

        Assert.True(panel.Max(r => r.StartedAt!.Value) < panel.Min(r => r.EndedAt!.Value),
            $"The Planners' Runs didn't all run at once: {string.Join("; ", panel.Select(r => $"{r.StartedAt:O} to {r.EndedAt:O}"))}");
        Assert.True(synthesis.StartedAt >= panel.Max(r => r.EndedAt!.Value));
    }

    [Fact]
    public async Task A_Planners_Run_gone_wrong_waits_in_the_Inbox_and_going_on_without_it_synthesises_the_plans_that_finished()
    {
        const long issue = 180;
        var (ola, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Ola, "Ola's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("WITHOUT", "sofa-without", new() { ["Triage"] = "STUB: outcome full" }, specGate: "Auto");
        await _flows.ChangeAgentAsync(project, "Robust Planner", "STUB: hang");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-without", FakeGitHub.Ola);
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var running = await _flows.WorkItemUntilAsync(ola, project, "WITHOUT-1",
                w => w.Runs.Count(r => r.AgentName == "Robust Planner") == attempt && w.Runs.Last(r => r.AgentName == "Robust Planner").EndedAs is null);
            var runId = running.Runs.Last(r => r.AgentName == "Robust Planner").RunId;
            await _runs.RunningContainerAsync(ola, runId);
            await StubWorker.KillAsync(runId, Cancellation);
        }

        var goneWrong = await _flows.WorkItemUntilAsync(ola, project, "WITHOUT-1", w => w is { State: "AwaitsUser", Waiting.Kind: "RunGoneWrong" });
        var inTheInbox = await _flows.InboxUntilAsync(ola, items => items.SingleOrDefault(i => i.Kind == "RunGoneWrong" && i.WorkItemKey == "WITHOUT-1"));
        using var goingOnWithout = await _flows.DecideAsync(ola, project, "WITHOUT-1", $"runs/{goneWrong.Waiting!.WaitId}/going-on-without", new { });
        var planned = await _flows.WorkItemUntilAsync(ola, project, "WITHOUT-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var brief = await _flows.BriefOfAsync(ola, planned.Runs.Single(r => r.Step == "Synthesis").RunId);

        Assert.True(goneWrong.Waiting.MayGoOnWithoutIt);
        Assert.Equal("Robust Planner", goneWrong.Runs.Single(r => r.RunId == goneWrong.Waiting.WaitId).AgentName);
        Assert.Equal(goneWrong.Waiting.Why, inTheInbox.Detail);
        Assert.Equal(HttpStatusCode.OK, goingOnWithout.StatusCode);
        Assert.True(planned.Runs.Single(r => r.RunId == goneWrong.Waiting.WaitId).GoneOnWithout);
        Assert.Contains("- the Robust Planner's Run went wrong, and a User went on without it", brief);
        Assert.Contains("- the Simplest Planner's plan, the Contribution of Run", brief);
        Assert.Contains("- the Experience Planner's plan, the Contribution of Run", brief);
    }

    [Fact]
    public async Task A_Synthesis_of_plans_too_large_to_read_at_once_reads_the_Work_Item_in_parts_and_reads_every_plan()
    {
        const long issue = 260;
        var (ivo, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Ivo, "Ivo's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("PARTS", "sofa-parts", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = "STUB: contribute 15 KB",
        }, specGate: "Auto");
        using (var ada = await sofa.AdaSignedInAsync(Cancellation))
        {
            await TestProjects.ChangePhaseAsync(ada, (await sofa.SetUp).FirstUser.WorkspaceId, project, "Plan", discussionRounds: 0);
        }

        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-parts", FakeGitHub.Ivo);
        var planned = await _flows.WorkItemUntilAsync(ivo, project, "PARTS-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var synthesis = planned.Runs.Single(r => r.Step == "Synthesis");
        var said = (await _runs.WholeTranscriptAsync(ivo, synthesis.RunId))
            .Single(e => e.Role == "System" && e.Text?.StartsWith("stub_read_work_item: ", StringComparison.Ordinal) == true).Text!;
        var read = JsonSerializer.Deserialize<WorkItemReadByTheStub>(said["stub_read_work_item: ".Length..], new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.True(read.Parts >= 2, $"The Synthesis read the Work Item in {read.Parts} part(s).");
        Assert.InRange(read.LongestPart, 1, 30_000);
        Assert.Equal(["Experience Planner", "Robust Planner", "Simplest Planner"], read.Panel.Order());
        Assert.Equal(3, read.LongContributionsEnded);
    }

    private sealed record WorkItemReadByTheStub(int Parts, int LongestPart, List<string> Panel, int LongContributionsEnded);
}
