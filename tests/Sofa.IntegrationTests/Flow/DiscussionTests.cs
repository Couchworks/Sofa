using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class DiscussionTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;

    private readonly TestRuns _runs = new(sofa);
    private readonly TestFlows _flows = new(sofa);

    [Fact]
    public async Task A_Discussion_in_which_every_Planner_agrees_skips_the_revision_and_takes_the_Synthesis_to_the_Approve_Gate()
    {
        const long issue = 190;
        var (abe, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Abe, "Abe's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("AGREE", "sofa-agree", new() { ["Triage"] = "STUB: outcome full" }, specGate: "Auto");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-agree", FakeGitHub.Abe);
        var planned = await _flows.WorkItemUntilAsync(abe, project, "AGREE-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var synthesis = planned.Runs.Single(r => r.Step == "Synthesis");
        var comments = planned.Runs.Where(r => r.Step == "Comment").ToList();
        var commentBrief = await _flows.BriefOfAsync(abe, comments[1].RunId);
        var commentRead = WorkItemReadIn(await _runs.WholeTranscriptAsync(abe, comments[1].RunId));

        Assert.Equal(["Simplest Planner", "Robust Planner", "Experience Planner"], comments.Select(r => r.AgentName));
        Assert.All(comments, comment => Assert.Equal((1, "Finished: agrees"), (comment.Round, comment.EndedAs)));
        Assert.DoesNotContain(planned.Runs, r => r.Step == "Revision");
        Assert.Contains("## Commenting on the plan, round 1 of 2", commentBrief);
        Assert.Contains($"the Lead's plan, the Contribution of Run {synthesis.RunId}", commentBrief);
        Assert.Contains($"the Synthesis by the Lead (Run {synthesis.RunId})", commentRead);
        var end = Assert.Single(planned.PhaseEnds, e => e.Phase == "Plan");
        Assert.Equal((synthesis.RunId, false), (end.RunId, end.RanOutOfRounds));
        Assert.Equal("Its Plan waits for a User's approval.", planned.Waiting!.Why);
    }

    [Fact]
    public async Task A_Discussion_ends_by_agreement_when_the_Lead_answers_a_Planners_objection_and_its_revision_waits_at_the_Gate()
    {
        const long issue = 200;
        var (bo, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Bo, "Bo's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("AGREED", "sofa-agreed", new() { ["Triage"] = "STUB: outcome full" }, specGate: "Auto");
        await _flows.ChangeAgentAsync(project, "Robust Planner", "STUB: outcome objects");
        await _flows.ChangeAgentAsync(project, "Lead", "STUB: outcome agreed");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-agreed", FakeGitHub.Bo);
        var planned = await _flows.WorkItemUntilAsync(bo, project, "AGREED-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var revision = Assert.Single(planned.Runs, r => r.Step == "Revision");
        var robustComment = planned.Runs.Single(r => r is { Step: "Comment", AgentName: "Robust Planner" });
        var revisionBrief = await _flows.BriefOfAsync(bo, revision.RunId);
        var planReport = await _flows.ReportOnAsync(issue, "Plan");

        Assert.Equal((1, "Finished: agreed", "Lead"), (revision.Round, revision.EndedAs, revision.AgentName));
        Assert.Equal("Finished: objects", robustComment.EndedAs);
        Assert.Contains("## Revising the plan, round 1 of 2", revisionBrief);
        Assert.Contains($"- the Robust Planner objects, in the Contribution of Run {robustComment.RunId}", revisionBrief);
        var end = Assert.Single(planned.PhaseEnds, e => e.Phase == "Plan");
        Assert.Equal((revision.RunId, "planned", false), (end.RunId, end.Outcome, end.RanOutOfRounds));
        Assert.Equal(revision.RunId, planned.Waiting!.WaitId);
        Assert.StartsWith("### Plan · AGREED-1", planReport.Body);
    }

    [Fact]
    public async Task A_Discussion_that_runs_out_of_rounds_takes_its_last_revision_to_the_Gate_marked_so_with_the_objections_open()
    {
        const long issue = 210;
        var (cy, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Cy, "Cy's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("ROUNDS", "sofa-rounds", new() { ["Triage"] = "STUB: outcome full" }, specGate: "Auto");
        await _flows.ChangeAgentAsync(project, "Experience Planner", "STUB: outcome objects");
        await _flows.ChangeAgentAsync(project, "Lead", "STUB: outcome revised");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-rounds", FakeGitHub.Cy);
        var planned = await _flows.WorkItemUntilAsync(cy, project, "ROUNDS-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var inTheInbox = await _flows.InboxUntilAsync(cy, items => items.SingleOrDefault(i => i.Kind == "Approval" && i.WorkItemKey == "ROUNDS-1"));
        var revisions = planned.Runs.Where(r => r.Step == "Revision").ToList();
        var lastRevisionBrief = await _flows.BriefOfAsync(cy, revisions[^1].RunId);
        var secondRoundRead = WorkItemReadIn(await _runs.WholeTranscriptAsync(cy,
            planned.Runs.Single(r => r is { Step: "Comment", Round: 2, AgentName: "Simplest Planner" }).RunId));

        Assert.Equal([1, 2], revisions.Select(r => r.Round));
        Assert.All(revisions, revision => Assert.Equal("Finished: revised", revision.EndedAs));
        Assert.Equal(6, planned.Runs.Count(r => r.Step == "Comment"));
        Assert.Contains("This is the Discussion's last round", lastRevisionBrief);
        Assert.Contains($"the revision of round 1 by the Lead (Run {revisions[0].RunId})", secondRoundRead);
        var end = Assert.Single(planned.PhaseEnds, e => e.Phase == "Plan");
        Assert.Equal((revisions[^1].RunId, true), (end.RunId, end.RanOutOfRounds));
        const string why = "Its Plan waits for a User's approval, its Discussion having run out of rounds with 1 objection open.";
        Assert.Equal(why, planned.Waiting!.Why);
        Assert.Equal(why, inTheInbox.Detail);
    }
}
