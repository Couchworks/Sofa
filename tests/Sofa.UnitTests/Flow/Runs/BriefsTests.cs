using Sofa.Contracts.Flow;
using Sofa.Flow.Projects;
using Sofa.Flow.Runs;
using Sofa.Flow.WorkItems;

namespace Sofa.UnitTests.Flow.Runs;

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
    [InlineData(PhaseName.Review, "Lead")]
    [InlineData(PhaseName.Integrate, "Integrator")]
    public void A_Brief_is_Sofas_preamble_the_Agents_role_and_the_Phases_instructions_naming_the_Work_Items_key(PhaseName phase, string role)
    {
        var brief = BriefOf(phase);

        Assert.StartsWith($"You are the {role} of Project DEMO, on a Run of its {phase} Phase on Work Item DEMO-1: Add a dark mode toggle.", brief);
        Assert.Contains("Read your Work Item with Sofa's read_work_item tool first, every part of it when it says it reads in parts.", brief);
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
        Assert.Contains("`reviewed`", DefaultFlow.ReviewInstructions);
        Assert.Contains("gh pr diff", DefaultFlow.ReviewInstructions);
        Assert.Contains("`integrated`", DefaultFlow.IntegrateInstructions);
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
    public void An_Integrators_Brief_on_a_child_says_to_merge_the_Integration_branch_into_the_childs_branch_run_the_tests_and_push_it()
    {
        var phase = Default.Phases.Single(p => p.Name == PhaseName.Integrate);
        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), phase, Default.Agents.Single(a => a.Id == phase.CastAgentId),
            Integration: new IntegrationInBrief("https://github.com/acme/demo/pull/7", "sofa/DEMO-1", "sofa/DEMO-0", OnTheRoot: false)));

        Assert.Contains("## The conflict to resolve", brief);
        Assert.Contains("https://github.com/acme/demo/pull/7 no longer merges into its Integration branch, sofa/DEMO-0", brief);
        Assert.Contains("`git merge origin/sofa/DEMO-0`", brief);
        Assert.Contains("push sofa/DEMO-1", brief);
        Assert.Contains("run the Project's tests", brief);
        Assert.Contains("Never rebase or force-push", brief);
        Assert.Contains("`integrated`", brief);
        Assert.Contains("Sofa merges the pull request into sofa/DEMO-0 without a new Review", brief);
    }

    [Fact]
    public void An_Integrators_Brief_on_the_root_says_to_merge_the_main_branch_into_the_Integration_branch_and_push_it()
    {
        var phase = Default.Phases.Single(p => p.Name == PhaseName.Integrate);
        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), phase, Default.Agents.Single(a => a.Id == phase.CastAgentId),
            Integration: new IntegrationInBrief("https://github.com/acme/demo/pull/9", "sofa/DEMO-1", "HEAD", OnTheRoot: true)));

        Assert.Contains("https://github.com/acme/demo/pull/9 no longer merges into the main branch", brief);
        Assert.Contains("Your own branch is the Integration branch, sofa/DEMO-1", brief);
        Assert.Contains("`git merge origin/HEAD`", brief);
        Assert.Contains("push sofa/DEMO-1", brief);
        Assert.DoesNotContain("## The conflict to resolve", BriefOf(PhaseName.Implement));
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

    [Fact]
    public void An_Integrators_Brief_on_a_blocked_root_says_to_merge_the_Integration_branches_of_the_Requests_blocking_it_into_its_own_and_push_it()
    {
        var phase = Default.Phases.Single(p => p.Name == PhaseName.Integrate);
        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), phase, Default.Agents.Single(a => a.Id == phase.CastAgentId),
            Integration: new IntegrationInBrief(null, "sofa/DEMO-1", "HEAD", OnTheRoot: true, BlockingBranches: ["sofa/DEMO-4", "sofa/DEMO-5"])));

        Assert.Contains("## The work to merge in", brief);
        Assert.Contains("DEMO-1 is Blocked by other Requests and builds on their Integration branches, sofa/DEMO-4 and sofa/DEMO-5", brief);
        Assert.Contains("`git merge origin/sofa/DEMO-4`", brief);
        Assert.Contains("`git merge origin/sofa/DEMO-5`", brief);
        Assert.Contains("`git merge origin/HEAD`", brief);
        Assert.Contains("push sofa/DEMO-1", brief);
        Assert.Contains("Never rebase or force-push", brief);
        Assert.DoesNotContain("## The conflict to resolve", brief);
    }

    [Theory]
    [InlineData(PhaseName.Implement)]
    [InlineData(PhaseName.Review)]
    public void A_Builders_and_a_Reviewers_Brief_on_a_blocked_root_name_the_work_it_builds_on_as_not_its_own(PhaseName name)
    {
        var phase = Default.Phases.Single(p => p.Name == name);
        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), phase, Default.Agents.Single(a => a.Id == phase.CastAgentId), BuildsOn: ["DEMO-4"]));

        Assert.Contains("## The work it builds on", brief);
        Assert.Contains("DEMO-1 is Blocked by DEMO-4: its branch, sofa/DEMO-1, started from sofa/DEMO-4", brief);
        Assert.Contains("`git diff origin/sofa/DEMO-4...HEAD`", brief);
        Assert.DoesNotContain("## The work it builds on", BriefOf(name));
    }

    [Theory]
    [InlineData(PhaseName.Plan)]
    [InlineData(PhaseName.Implement)]
    [InlineData(PhaseName.Review)]
    public void A_follow_ups_Brief_gives_the_Finding_it_follows_up_as_the_work_to_do(PhaseName name)
    {
        var phase = Default.Phases.Single(p => p.Name == name);
        var followUp = new FollowUpInBrief("DEMO-1", 2, "Rename the helper", "`doIt` says nothing.", "src/list.ts, line 3", "Not this change's.");

        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), phase, Default.Agents.Single(a => a.Id == phase.CastAgentId), FollowUp: followUp));

        Assert.Contains("## A follow-up of DEMO-1", brief);
        Assert.Contains("This Work Item is a follow-up of Finding 2 of DEMO-1", brief);
        Assert.Contains("### Rename the helper\n\n`doIt` says nothing.\n\n**Where:** src/list.ts, line 3\n\n**Why it is a follow-up:** Not this change's.", brief);
        Assert.DoesNotContain("## A follow-up of", BriefOf(name));
    }

    private static readonly FindingInBrief NullCheck = new(1, 1, "Correctness Reviewer", "The filter forgets a null tag",
        "A list item without a tag throws.", Blocking: true, "src/list.ts, lines 12 to 18", null, null, null);

    private static readonly FindingInBrief Rename = new(2, 1, "Standards Reviewer", "Rename the helper", "`doIt` says nothing.",
        Blocking: false, null, null, null, null);

    private static string ReviewBriefOf(Agent agent, PatternStep step, ReviewInBrief review, PhaseName phaseName = PhaseName.Review) =>
        Briefs.For(new BriefOfARun(Demo, DemoOne(), Default.Phases.Single(p => p.Name == phaseName), agent, step, Review: review));

    private static Agent AgentNamed(string name) => Default.Agents.Single(a => a.Name == name);

    [Fact]
    public void A_Reviewers_Brief_in_the_first_round_asks_for_Findings_on_its_own_beside_the_other_Reviewers()
    {
        var brief = ReviewBriefOf(AgentNamed("Correctness Reviewer"), PatternStep.Panel,
            new ReviewInBrief(1, [], [], 0, 2, "https://github.com/acme/demo/pull/7", ["Correctness Reviewer", "Standards Reviewer"]));

        Assert.Contains("## On the Review's Panel, round 1", brief);
        Assert.Contains("the Correctness Reviewer and the Standards Reviewer each review", brief);
        Assert.Contains("https://github.com/acme/demo/pull/7", brief);
        Assert.Contains("finish's `findings`", brief);
        Assert.DoesNotContain("## Findings of earlier rounds", brief);
    }

    [Fact]
    public void A_Reviewers_Brief_in_a_later_round_lists_the_earlier_Findings_and_how_each_was_settled_so_none_is_raised_again()
    {
        var brief = ReviewBriefOf(AgentNamed("Standards Reviewer"), PatternStep.Panel, new ReviewInBrief(2, [],
        [
            NullCheck with { SettledAs = Settlements.Fix, Reason = "It crashes the page.", FixRound = 1 },
            Rename with { SettledAs = Settlements.Dismiss, Reason = "The Project names helpers so." },
        ], 1, 2, "https://github.com/acme/demo/pull/7", ["Correctness Reviewer", "Standards Reviewer"]));

        Assert.Contains("## Findings of earlier rounds", brief);
        Assert.Contains("### Finding 1: The filter forgets a null tag", brief);
        Assert.Contains("Raised in round 1 by the Correctness Reviewer, blocking, at src/list.ts, lines 12 to 18.", brief);
        Assert.Contains("Settled as `fix`, made in fix round 1: It crashes the page.", brief);
        Assert.Contains("Settled as `dismiss`: The Project names helpers so.", brief);
        Assert.Contains("Raise no Finding again that was dismissed or made a follow-up", brief);
    }

    [Fact]
    public void The_triage_Brief_lists_the_rounds_Findings_by_number_and_asks_the_Lead_to_settle_every_one()
    {
        var brief = ReviewBriefOf(AgentNamed("Lead"), PatternStep.Triage,
            new ReviewInBrief(1, [NullCheck, Rename], [], 0, 2, "https://github.com/acme/demo/pull/7", ["Correctness Reviewer", "Standards Reviewer"]));

        Assert.Contains("## Triaging the Review's Findings, round 1", brief);
        Assert.Contains("### Finding 1: The filter forgets a null tag", brief);
        Assert.Contains("Raised by the Correctness Reviewer, blocking, at src/list.ts, lines 12 to 18.", brief);
        Assert.Contains("A list item without a tag throws.", brief);
        Assert.Contains("### Finding 2: Rename the helper", brief);
        Assert.Contains("Raised by the Standards Reviewer, not blocking.", brief);
        Assert.Contains("Settle every one of Findings 1 and 2 in finish's `settlements`", brief);
        Assert.Contains("`fix`", brief);
        Assert.Contains("`follow-up`", brief);
        Assert.Contains("`dismiss`", brief);
        Assert.Contains("fix round 1 of 2", brief);
    }

    [Fact]
    public void A_fix_rounds_Brief_lists_only_its_fixes_and_pushes_to_the_pull_requests_branch_without_a_new_pull_request()
    {
        var brief = ReviewBriefOf(AgentNamed("Builder"), PatternStep.Solo, new ReviewInBrief(1,
            [NullCheck with { SettledAs = Settlements.Fix, Reason = "It crashes the page.", FixRound = 1 }], [], 1, 2,
            "https://github.com/acme/demo/pull/7", []), PhaseName.Implement);

        Assert.Contains("## Fixing the Review's Findings, fix round 1 of 2", brief);
        Assert.Contains("### Finding 1: The filter forgets a null tag", brief);
        Assert.Contains("Settled as `fix`: It crashes the page.", brief);
        Assert.Contains("https://github.com/acme/demo/pull/7", brief);
        Assert.Contains("Open no new pull request", brief);
        Assert.DoesNotContain("Rename the helper", brief);
    }

    [Theory]
    [InlineData(PatternStep.Solo)]
    [InlineData(PatternStep.Synthesis)]
    [InlineData(PatternStep.Revision)]
    public void A_Run_writing_the_plan_is_told_to_list_the_children_it_splits_the_work_into(PatternStep step)
    {
        var phase = Default.Phases.Single(p => p.Name == PhaseName.Plan);
        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), phase, Default.Agents.Single(a => a.Id == phase.CastAgentId), step,
            Discussion: step == PatternStep.Revision ? new DiscussionRound(1, 2, Guid.NewGuid(), []) : null));

        Assert.Contains("## Splitting the work into child Work Items", brief);
        Assert.Contains("finish's `children`", brief);
        Assert.Contains("by their place in the list, from 1", brief);
    }

    [Fact]
    public void A_Planner_on_the_Panel_lists_no_children_in_finish()
    {
        var phase = Default.Phases.Single(p => p.Name == PhaseName.Plan);
        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), phase, Default.Agents.Single(a => a.Id == phase.CastAgentId), PatternStep.Panel));

        Assert.DoesNotContain("## Splitting the work into child Work Items", brief);
    }

    [Theory]
    [InlineData(PhaseName.Implement)]
    [InlineData(PhaseName.Review)]
    public void A_childs_Brief_says_its_part_of_the_root_what_it_covers_its_criteria_and_what_its_siblings_cover(PhaseName name)
    {
        var phase = Default.Phases.Single(p => p.Name == name);
        var part = new PartOfASplit("DEMO-1", "Add a settings page", 3, "The choice of font size.", ["The font size applies everywhere."],
        [
            new SiblingInBrief("DEMO-2", "Settings page", BlocksIt: true),
            new SiblingInBrief("DEMO-3", "Theme switch", BlocksIt: false),
        ]);

        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), phase, Default.Agents.Single(a => a.Id == phase.CastAgentId), Part: part));

        Assert.Contains("""
            ## Its part of DEMO-1

            This Work Item is child 3 of DEMO-1, Add a settings page, whose approved plan split it into child Work Items, each built and reviewed on its own. Its spec and plan are DEMO-1's, which read_work_item shows. This child covers:

            The choice of font size.

            It meets these acceptance criteria of the spec:

            - The font size applies everywhere.

            Its siblings cover the rest; leave their parts to them:

            - DEMO-2, Settings page, done before this one started
            - DEMO-3, Theme switch
            """, brief);
    }

    [Fact]
    public void A_child_resolving_a_conflict_is_told_its_pull_request_conflicts_with_its_Integration_branch()
    {
        var phase = Default.Phases.Single(p => p.Name == PhaseName.Implement);
        var part = new PartOfASplit("DEMO-1", "Add a settings page", 1, "The page.", [], [], "sofa/DEMO-1");

        var brief = Briefs.For(new BriefOfARun(Demo, DemoOne(), phase, Default.Agents.Single(a => a.Id == phase.CastAgentId),
            ResolvingConflictOf: "https://github.com/acme/demo/pull/7", Part: part));

        Assert.Contains("https://github.com/acme/demo/pull/7 conflicts with its Integration branch sofa/DEMO-1 since another merge", brief);
    }

    [Fact]
    public void A_childs_Implement_branches_from_its_Integration_branch_and_opens_its_pull_request_into_it_and_its_Review_reads_the_diff_against_it()
    {
        var part = new PartOfASplit("DEMO-1", "Add a settings page", 1, "The page.", [], [], "sofa/DEMO-1");
        var implement = Default.Phases.Single(p => p.Name == PhaseName.Implement);
        var review = Default.Phases.Single(p => p.Name == PhaseName.Review);

        var building = Briefs.For(new BriefOfARun(Demo, DemoOne(), implement, Default.Agents.Single(a => a.Id == implement.CastAgentId), Part: part));
        var reviewing = Briefs.For(new BriefOfARun(Demo, DemoOne(), review, Default.Agents.Single(a => a.Id == review.CastAgentId), Part: part));

        Assert.Contains("## Its Integration branch", building);
        Assert.Contains("Its pull request goes into DEMO-1's Integration branch, sofa/DEMO-1, not the main branch", building);
        Assert.Contains("`gh pr create --base sofa/DEMO-1 --title … --body …`", building);
        Assert.Contains("read its diff against the Integration branch with `git diff origin/sofa/DEMO-1...`", reviewing);
    }

    private static Project KeepingKnowledge()
    {
        var keeping = new Project
        {
            Id = Demo.Id, WorkspaceId = Demo.WorkspaceId, Key = Demo.Key, Name = Demo.Name, RequestConnectionId = Demo.RequestConnectionId,
            RequestRepository = Demo.RequestRepository, RequestLabel = Demo.RequestLabel, CodeConnectionId = Demo.CodeConnectionId,
            CodeRepositories = Demo.CodeRepositories,
        };
        keeping.KeepKnowledgeIn(new KnowledgeBinding(Demo.CodeConnectionId, "acme/docs", "docs/adr/", "CONTEXT.md"));
        return keeping;
    }

    private static string BriefKeepingKnowledge(PhaseName name, PatternStep step = PatternStep.Solo)
    {
        var phase = Default.Phases.Single(p => p.Name == name);
        return Briefs.For(new BriefOfARun(KeepingKnowledge(), DemoOne(), phase, Default.Agents.Single(a => a.Id == phase.CastAgentId), step,
            Discussion: step == PatternStep.Revision ? new DiscussionRound(1, 2, Guid.NewGuid(), []) : null));
    }

    [Fact]
    public void A_Brief_names_the_Knowledge_tools_and_where_Knowledge_lives_when_the_Project_keeps_it()
    {
        var brief = BriefKeepingKnowledge(PhaseName.Spec);

        Assert.Contains("## The Project's Knowledge", brief);
        Assert.Contains("acme/docs", brief);
        Assert.Contains("`docs/adr/`", brief);
        Assert.Contains("`CONTEXT.md`", brief);
        Assert.Contains("read_glossary", brief);
        Assert.Contains("list_decisions", brief);
        Assert.Contains("read_decision", brief);
    }

    [Fact]
    public void A_Brief_of_a_Project_keeping_no_Knowledge_names_no_Knowledge_tools()
    {
        Assert.All(Enum.GetValues<PhaseName>().Where(p => p != PhaseName.Validate), phase =>
        {
            Assert.DoesNotContain("read_glossary", BriefOf(phase));
            Assert.DoesNotContain("## The Project's Knowledge", BriefOf(phase));
        });
    }

    [Theory]
    [MemberData(nameof(Contracts.Knowledge.ProposalRulesTests.Proposing), MemberType = typeof(Contracts.Knowledge.ProposalRulesTests))]
    public void A_Spec_or_a_Run_writing_the_plan_of_a_Project_keeping_Knowledge_is_told_to_propose_new_decisions_and_Terms_in_finish(PhaseName phase, PatternStep step)
    {
        var brief = BriefKeepingKnowledge(phase, step);

        Assert.Contains("## Proposing decisions and Terms", brief);
        Assert.Contains("finish's `proposals`", brief);
        Assert.Contains("`supersedes`", brief);
        Assert.Contains("`redefines`", brief);
    }

    [Theory]
    [InlineData(PhaseName.Plan, PatternStep.Panel)]
    [InlineData(PhaseName.Plan, PatternStep.Comment)]
    [InlineData(PhaseName.Implement, PatternStep.Solo)]
    [InlineData(PhaseName.Review, PatternStep.Solo)]
    public void A_Planner_on_the_Panel_and_every_other_Run_proposes_nothing(PhaseName phase, PatternStep step)
    {
        Assert.DoesNotContain("## Proposing decisions and Terms", BriefKeepingKnowledge(phase, step));
    }

    [Fact]
    public void A_Spec_of_a_Project_keeping_no_Knowledge_proposes_nothing()
    {
        Assert.DoesNotContain("## Proposing decisions and Terms", BriefOf(PhaseName.Spec));
        Assert.DoesNotContain("## Proposing decisions and Terms", BriefOf(PhaseName.Plan));
    }
}
