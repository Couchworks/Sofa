using Sofa.Contracts.Flow;
using Sofa.Flow.Projects;
using Sofa.Flow.Runs;
using Sofa.Flow.WorkItems;

namespace Sofa.UnitTests.Flow;

public class BriefsTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly (IReadOnlyList<Agent> Agents, IReadOnlyList<Phase> Phases) Default =
        DefaultFlow.For(ProjectId, Guid.NewGuid(), Guid.NewGuid(), Now);

    private static readonly Project Demo = new()
    {
        Id = ProjectId,
        WorkspaceId = Guid.NewGuid(),
        Key = "DEMO",
        Name = "Demo",
        RequestConnectionId = Guid.NewGuid(),
        RequestRepository = "acme/demo",
        RequestLabel = "sofa",
        CodeConnectionId = Guid.NewGuid(),
        CodeRepositories = ["acme/demo"],
    };

    private static WorkItem DemoOne() => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = Demo.WorkspaceId,
        ProjectId = ProjectId,
        Number = 1,
        Key = "DEMO-1",
        Title = "Add a dark mode toggle",
        RequestId = Guid.NewGuid(),
        RequestRepository = "acme/demo",
        RequestNumber = 12,
        RequestUrl = "https://github.com/acme/demo/issues/12",
        DelegatingUserId = Guid.NewGuid(),
        OpenedAt = Now,
    };

    private static string BriefOf(PhaseName name)
    {
        var phase = Default.Phases.Single(p => p.Name == name);
        return Briefs.For(new BriefOfARun(Demo, DemoOne(), phase, Default.Agents.Single(a => a.Id == phase.CastAgentId)));
    }

    [Theory]
    [InlineData(PhaseName.Triage, "Triager")]
    [InlineData(PhaseName.Spec, "Lead")]
    [InlineData(PhaseName.Plan, "Lead")]
    [InlineData(PhaseName.Implement, "Builder")]
    public void A_Brief_is_Sofas_preamble_the_Agents_role_and_the_Phases_instructions_naming_the_Work_Items_key(PhaseName phase, string role)
    {
        var brief = BriefOf(phase);

        Assert.StartsWith($"You are the {role} of Project DEMO, on a Run of its {phase} Phase on Work Item DEMO-1: Add a dark mode toggle.", brief);
        Assert.Contains("Read your Work Item with Sofa's read_work_item tool first.", brief);
        Assert.Contains("Its key, DEMO-1, starts the title of any pull request you open.", brief);
        Assert.Contains($"## As the {role}\n\n{Default.Agents.Single(a => a.Role.ToString() == role).Instructions}", brief);
        Assert.Contains($"## In the {phase} Phase\n\n{DefaultFlow.InstructionsFor(phase)}", brief);
    }

    [Fact]
    public void Each_default_Phase_says_which_Outcome_finishes_it_and_Implement_opens_its_pull_request_with_a_screenshot()
    {
        Assert.Contains("`small`", DefaultFlow.TriageInstructions);
        Assert.Contains("`full`", DefaultFlow.TriageInstructions);
        Assert.Contains("`specified`", DefaultFlow.SpecInstructions);
        Assert.Contains("ask one Question", DefaultFlow.SpecInstructions);
        Assert.Contains("`planned`", DefaultFlow.PlanInstructions);
        Assert.Contains("`implemented`", DefaultFlow.ImplementInstructions);
        Assert.Contains("gh pr create", DefaultFlow.ImplementInstructions);
        Assert.Contains("playwright screenshot", DefaultFlow.ImplementInstructions);
        Assert.All(Default.Phases, phase => Assert.Equal(DefaultFlow.InstructionsFor(phase.Name), phase.Instructions));
    }

    [Fact]
    public void A_Run_resolving_a_conflict_is_told_to_merge_the_main_branch_into_its_own_branch_and_push_without_a_new_pull_request()
    {
        var phase = Default.Phases.Single(p => p.Name == PhaseName.Implement);
        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), phase, Default.Agents.Single(a => a.Id == phase.CastAgentId),
            ResolvingConflictOf: "https://github.com/acme/demo/pull/7"));

        Assert.Contains("## Resolving a conflict", brief);
        Assert.Contains("https://github.com/acme/demo/pull/7 conflicts with the main branch", brief);
        Assert.Contains("gh pr view https://github.com/acme/demo/pull/7 --json baseRefName", brief);
        Assert.Contains("git merge origin/", brief);
        Assert.Contains("Open no new pull request", brief);
        Assert.DoesNotContain("## Resolving a conflict", BriefOf(PhaseName.Implement));
    }

    [Fact]
    public void A_Planners_Brief_on_a_Panel_says_it_plans_on_its_own_beside_the_other_Planners_for_the_Lead_to_synthesise()
    {
        var plan = Default.Phases.Single(p => p.Name == PhaseName.Plan);
        var robust = Default.Agents.Single(a => a.Name == "Robust Planner");

        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), plan, robust, PatternStep.Panel,
            [new PanelRun(null, "Simplest Planner", null), new PanelRun(null, "Experience Planner", null)]));

        Assert.StartsWith("You are the Robust Planner of Project DEMO, on a Run of its Plan Phase", brief);
        Assert.Contains($"## As the Robust Planner\n\n{robust.Instructions}", brief);
        Assert.Contains("## On the Plan's Panel", brief);
        Assert.Contains("the Simplest Planner and the Experience Planner each write a plan of their own at the same time", brief);
        Assert.Contains("You don't read their plans, nor they yours", brief);
        Assert.Contains("the Lead synthesises them", brief);
    }

    [Fact]
    public void The_Synthesis_Brief_names_every_plan_of_the_Panel_and_asks_the_Lead_to_keep_merge_and_discard_parts_with_reasons()
    {
        var plan = Default.Phases.Single(p => p.Name == PhaseName.Plan);
        var lead = Default.Agents.Single(a => a.Id == plan.CastAgentId);
        var simplest = Guid.NewGuid();
        var experience = Guid.NewGuid();

        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), plan, lead, PatternStep.Synthesis,
        [
            new PanelRun(simplest, "Simplest Planner", "planned"),
            new PanelRun(Guid.NewGuid(), "Robust Planner", null),
            new PanelRun(experience, "Experience Planner", "planned"),
        ]));

        Assert.StartsWith("You are the Lead of Project DEMO, on a Run of its Plan Phase", brief);
        Assert.Contains("## Synthesising the Panel's plans", brief);
        Assert.Contains($"- the Simplest Planner's plan, the Contribution of Run {simplest}", brief);
        Assert.Contains($"- the Experience Planner's plan, the Contribution of Run {experience}", brief);
        Assert.Contains("- the Robust Planner's Run went wrong, and a User went on without it", brief);
        Assert.Contains("keep, merge and discard their parts, giving your reasons for each", brief);
        Assert.Contains("Your Contribution is the plan", brief);
    }

    [Fact]
    public void A_Planners_comment_Brief_names_the_plan_under_discussion_and_asks_it_to_agree_or_object()
    {
        var plan = Default.Phases.Single(p => p.Name == PhaseName.Plan);
        var robust = Default.Agents.Single(a => a.Name == "Robust Planner");
        var synthesis = Guid.NewGuid();

        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), plan, robust, PatternStep.Comment,
            Discussion: new DiscussionRound(1, 2, synthesis, [])));

        Assert.Contains("## Commenting on the plan, round 1 of 2", brief);
        Assert.Contains($"the Lead's plan, the Contribution of Run {synthesis}", brief);
        Assert.Contains("from your own brief", brief);
        Assert.Contains("End with `agrees`", brief);
        Assert.Contains("or `objects`", brief);
        Assert.Contains("You don't write the plan", brief);
    }

    [Fact]
    public void The_Leads_revision_Brief_names_every_comment_of_the_round_and_asks_it_to_answer_each_objection()
    {
        var plan = Default.Phases.Single(p => p.Name == PhaseName.Plan);
        var lead = Default.Agents.Single(a => a.Id == plan.CastAgentId);
        var synthesis = Guid.NewGuid();
        var simplest = Guid.NewGuid();
        var robust = Guid.NewGuid();

        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), plan, lead, PatternStep.Revision,
            Discussion: new DiscussionRound(2, 2, synthesis,
            [
                new PanelRun(simplest, "Simplest Planner", "agrees"),
                new PanelRun(robust, "Robust Planner", "objects"),
                new PanelRun(Guid.NewGuid(), "Experience Planner", null),
            ])));

        Assert.Contains("## Revising the plan, round 2 of 2", brief);
        Assert.Contains($"the Contribution of Run {synthesis}", brief);
        Assert.Contains($"- the Simplest Planner agrees, in the Contribution of Run {simplest}", brief);
        Assert.Contains($"- the Robust Planner objects, in the Contribution of Run {robust}", brief);
        Assert.Contains("- the Experience Planner's comment went wrong, and a User went on without it", brief);
        Assert.Contains("revise the plan or overrule the objection, giving your reason", brief);
        Assert.Contains("Your Contribution is the whole plan as it now stands", brief);
        Assert.Contains("`agreed`", brief);
        Assert.Contains("`revised`", brief);
        Assert.Contains("This is the Discussion's last round", brief);
    }
}
