using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public sealed class TestPanels(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;

    private readonly TestRuns _runs = new(sofa);
    private readonly TestFlows _flows = new(sofa);

    public async Task<(List<TestRuns.Run> Panel, TestRuns.Run Synthesis, string LastPlannerRead)> PlannedByAPanelAsync(
        WebClientSignIn user, GitHubAccountOnFake by, string key, string label, long issue)
    {
        var project = await _flows.ProjectAsync(key, label, new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = "STUB: take 6s",
        }, specGate: "Auto");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list with a filter", "Sort by name, filter by tag.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list with a filter", label, by);
        var planned = await _flows.WorkItemUntilAsync(user, project, $"{key}-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var panelRuns = planned.Runs.Where(r => r is { Phase: "Plan", Step: "Panel" }).ToList();
        var synthesisRun = planned.Runs.Single(r => r is { Phase: "Plan", Step: "Synthesis" });
        var panel = new List<TestRuns.Run>();
        foreach (var run in panelRuns)
        {
            panel.Add(await _runs.UntilAsync(user, run.RunId, r => r.State == "Finished"));
        }

        var synthesis = await _runs.UntilAsync(user, synthesisRun.RunId, r => r.State == "Finished");
        var lastPlanner = panel.OrderBy(r => r.StartedAt).Last();
        var lastPlannerRead = WorkItemReadIn(await _runs.WholeTranscriptAsync(user, lastPlanner.Id));
        var synthesisRead = WorkItemReadIn(await _runs.WholeTranscriptAsync(user, synthesis.Id));
        var synthesisBrief = await _flows.BriefOfAsync(user, synthesis.Id);
        var planReport = await _flows.ReportOnAsync(issue, "Plan");

        Assert.Equal(["Simplest Planner", "Robust Planner", "Experience Planner"], panelRuns.Select(r => r.AgentName));
        Assert.Equal("Lead", synthesisRun.AgentName);
        Assert.Equal(synthesisRun.RunId, planned.Waiting!.WaitId);
        Assert.Equal(synthesisRun.RunId, planned.PhaseEnds.Single(e => e.Phase == "Plan").RunId);
        Assert.Contains("## Synthesising the Panel's plans", synthesisBrief);
        Assert.All(panelRuns, run => Assert.Contains($"plan, the Contribution of Run {run.RunId}", synthesisBrief));
        Assert.Equal(3, synthesisRead.Split("on its Panel by the").Length - 1);
        Assert.StartsWith($"### Plan · {key}-1", planReport.Body);
        return (panel, synthesis, lastPlannerRead);
    }
}
