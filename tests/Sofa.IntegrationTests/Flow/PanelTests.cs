using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class PanelTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;

    private readonly TestFlows _flows = new(sofa);
    private readonly TestPanels _panels = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Full_Requests_Plan_runs_its_three_Planners_one_after_another_on_a_Runner_running_one_before_the_Leads_Synthesis()
    {
        var (zoe, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Zoe, "Zoe's key", runsAtOnce: 1);

        var (panel, synthesis, lastPlannerRead) = await _panels.PlannedByAPanelAsync(zoe, FakeGitHub.Zoe, "ONEBYONE", "sofa-one-by-one", 170);

        var inTurn = panel.OrderBy(r => r.StartedAt).ToList();
        Assert.True(inTurn[1].StartedAt >= inTurn[0].EndedAt && inTurn[2].StartedAt >= inTurn[1].EndedAt,
            $"The Planners' Runs overlapped: {string.Join("; ", inTurn.Select(r => $"{r.StartedAt:O} to {r.EndedAt:O}"))}");
        Assert.True(synthesis.StartedAt >= inTurn[2].EndedAt);
        Assert.DoesNotContain("on its Panel by the", lastPlannerRead);
    }

    [Fact]
    public async Task A_Plan_lowered_to_two_Planners_and_no_Discussion_rounds_plans_the_next_Request_that_way()
    {
        const long issue = 240;
        var (fen, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Fen, "Fen's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("LOWERED", "sofa-lowered", new() { ["Triage"] = "STUB: outcome full" }, specGate: "Auto");
        Guid Named(string name) =>
            project.GetProperty("agents").EnumerateArray().Single(a => a.GetProperty("name").GetString() == name).GetProperty("id").GetGuid();
        List<Guid> planners = [Named("Simplest Planner"), Named("Robust Planner")];
        using (var ada = await sofa.AdaSignedInAsync(Cancellation))
        {
            await TestProjects.ChangePhaseAsync(ada, (await sofa.SetUp).FirstUser.WorkspaceId, project, "Plan", panel: planners, discussionRounds: 0);
        }

        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-lowered", FakeGitHub.Fen);
        var planned = await _flows.WorkItemUntilAsync(fen, project, "LOWERED-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var synthesis = planned.Runs.Single(r => r.Step == "Synthesis");

        Assert.Equal(["Simplest Planner", "Robust Planner"], planned.Runs.Where(r => r.Step == "Panel").Select(r => r.AgentName));
        Assert.DoesNotContain(planned.Runs, r => r.Step is "Comment" or "Revision");
        var end = Assert.Single(planned.PhaseEnds, e => e.Phase == "Plan");
        Assert.Equal((synthesis.RunId, false), (end.RunId, end.RanOutOfRounds));
        Assert.Equal(synthesis.RunId, planned.Waiting!.WaitId);
    }
}
