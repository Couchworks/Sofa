using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;
using Sofa.Execution.Runs;
using static Sofa.UnitTests.Contracts.Knowledge.ProposalRulesTests;

namespace Sofa.UnitTests.Execution.Runs;

public class RunRulesTests
{
    private static FinishRun Finishing(string outcome = "specified", string contribution = "The spec.", params string[] attachments) =>
        new(Guid.NewGuid(), Guid.NewGuid(), outcome, contribution, attachments);

    [Fact]
    public void A_Run_finishes_with_an_Outcome_of_its_Phase_and_a_Contribution()
    {
        Assert.Null(RunRules.ProblemWith(Finishing(), PhaseName.Spec));
        Assert.Contains("`small`, `full`", RunRules.ProblemWith(Finishing("specified"), PhaseName.Triage));
        Assert.NotNull(RunRules.ProblemWith(Finishing(contribution: " "), PhaseName.Spec));
        Assert.NotNull(RunRules.ProblemWith(Finishing(contribution: new string('x', RunLimits.LongestContribution + 1)), PhaseName.Spec));
    }

    [Fact]
    public void A_Contribution_has_at_most_its_limit_of_attachments()
    {
        var tooMany = Enumerable.Range(0, RunLimits.MostAttachments + 1).Select(n => $"shot-{n}.png").ToArray();

        Assert.Contains("at most", RunRules.ProblemWith(Finishing(attachments: tooMany), PhaseName.Spec));
        Assert.Null(RunRules.ProblemWith(Finishing(attachments: tooMany[..RunLimits.MostAttachments]), PhaseName.Spec));
    }

    [Theory]
    [InlineData("screenshot.png", "/work/screenshot.png")]
    [InlineData("./shots/../screenshot.png", "/work/screenshot.png")]
    [InlineData("/work/shots/dark.png", "/work/shots/dark.png")]
    public void An_attachment_is_a_file_in_the_working_directory(string path, string inside)
    {
        Assert.Equal(inside, RunRules.InTheWorkingDirectory(path));
        Assert.Null(RunRules.ProblemWithAttachmentPath(path));
    }

    [Theory]
    [InlineData("/claude/.credentials.json")]
    [InlineData("../claude/.credentials.json")]
    [InlineData("/proc/self/environ")]
    [InlineData("/work")]
    [InlineData("/workspace/x.png")]
    [InlineData("../../../../etc/passwd")]
    [InlineData("")]
    [InlineData("shot\n.png")]
    public void Nothing_outside_the_working_directory_is_attached(string path)
    {
        Assert.NotNull(RunRules.ProblemWithAttachmentPath(path));
    }

    [Fact]
    public void A_Question_has_its_text_and_an_id()
    {
        Assert.Null(RunRules.ProblemWith(new EndRunWithQuestion(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Follow the system?")));
        Assert.NotNull(RunRules.ProblemWith(new EndRunWithQuestion(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), " ")));
        Assert.NotNull(RunRules.ProblemWith(new EndRunWithQuestion(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, "Follow the system?")));
        Assert.NotNull(RunRules.ProblemWith(new EndRunWithQuestion(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new string('?', RunLimits.LongestQuestion + 1))));
    }

    [Fact]
    public void A_Discussion_rounds_Run_finishes_with_an_Outcome_of_its_step_not_of_its_Phase()
    {
        Assert.Null(RunRules.ProblemWith(Finishing("objects"), PhaseName.Plan, PatternStep.Comment));
        Assert.Contains("`agrees`, `objects`", RunRules.ProblemWith(Finishing("planned"), PhaseName.Plan, PatternStep.Comment));
        Assert.NotNull(RunRules.ProblemWith(Finishing("agreed"), PhaseName.Plan));
    }

    private static readonly RaisedFinding NullCheck = new("The filter forgets a null tag", "It throws.", Blocking: true, "src/list.ts", 12, 18);

    private static FinishRun Reviewing(params RaisedFinding[] findings) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "reviewed", "What I looked at.", [], findings);

    private static FinishRun Settling(params (int Finding, string As, string Reason)[] settlements) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "settled", "How I weighed them.", [],
            Settlements: [.. settlements.Select(s => new SettlementOfAFinding(s.Finding, s.As, s.Reason))]);

    [Fact]
    public void A_Reviewer_finishes_with_its_Findings_or_none()
    {
        Assert.Null(RunRules.ProblemWith(Reviewing(NullCheck, NullCheck with { File = null, FromLine = null, ToLine = null }), PhaseName.Review, PatternStep.Panel));
        Assert.Null(RunRules.ProblemWith(Reviewing(), PhaseName.Review, PatternStep.Panel));
    }

    [Fact]
    public void A_Finding_has_a_title_a_detail_and_lines_only_in_a_file_in_order()
    {
        Assert.Contains("title", RunRules.ProblemWith(Reviewing(NullCheck with { Title = " " }), PhaseName.Review, PatternStep.Panel));
        Assert.Contains("detail", RunRules.ProblemWith(Reviewing(NullCheck with { Detail = "" }), PhaseName.Review, PatternStep.Panel));
        Assert.Contains("lines", RunRules.ProblemWith(Reviewing(NullCheck with { File = null }), PhaseName.Review, PatternStep.Panel));
        Assert.Contains("lines", RunRules.ProblemWith(Reviewing(NullCheck with { FromLine = 18, ToLine = 12 }), PhaseName.Review, PatternStep.Panel));
        Assert.Contains("lines", RunRules.ProblemWith(Reviewing(NullCheck with { FromLine = 0 }), PhaseName.Review, PatternStep.Panel));
        Assert.Contains($"at most {FindingLimits.MostFindings}",
            RunRules.ProblemWith(Reviewing([.. Enumerable.Repeat(NullCheck, FindingLimits.MostFindings + 1)]), PhaseName.Review, PatternStep.Panel));
    }

    [Fact]
    public void Only_a_Reviewer_raises_Findings_and_only_the_triage_settles_them()
    {
        var raising = new FinishRun(Guid.NewGuid(), Guid.NewGuid(), "specified", "The spec.", [], [NullCheck]);
        var settling = new FinishRun(Guid.NewGuid(), Guid.NewGuid(), "reviewed", "Looked.", [], Settlements: [new SettlementOfAFinding(1, "fix", "Why.")]);

        Assert.Contains("Only a Reviewer", RunRules.ProblemWith(raising, PhaseName.Spec));
        Assert.Contains("Only the Lead's triage", RunRules.ProblemWith(settling, PhaseName.Review, PatternStep.Panel));
        Assert.Contains("Only a Reviewer", RunRules.ProblemWith(Settling((1, "fix", "Why.")) with { Findings = [NullCheck] }, PhaseName.Review, PatternStep.Triage, [1]));
    }

    [Fact]
    public void A_triage_settles_every_Finding_of_its_round_once_as_fix_follow_up_or_dismiss_with_its_reason()
    {
        Assert.Null(RunRules.ProblemWith(Settling((1, "fix", "It crashes."), (2, "Follow-up", "Later."), (3, "dismiss", "Not so.")),
            PhaseName.Review, PatternStep.Triage, [1, 2, 3]));
        Assert.Equal("Finding 3 is left unsettled: settle every Finding of the round, 1, 2 and 3, as `fix`, `follow-up` or `dismiss`.",
            RunRules.ProblemWith(Settling((1, "fix", "It crashes."), (2, "dismiss", "No.")), PhaseName.Review, PatternStep.Triage, [1, 2, 3]));
        Assert.Equal("This round has no Finding 9; its Findings are 1, 2 and 3.",
            RunRules.ProblemWith(Settling((1, "fix", "a"), (2, "fix", "b"), (3, "fix", "c"), (9, "fix", "d")), PhaseName.Review, PatternStep.Triage, [1, 2, 3]));
        Assert.Equal("Finding 1 is settled more than once.",
            RunRules.ProblemWith(Settling((1, "fix", "a"), (1, "dismiss", "b")), PhaseName.Review, PatternStep.Triage, [1]));
        Assert.Equal("`ignore` settles no Finding: settle Finding 1 as `fix`, `follow-up` or `dismiss`.",
            RunRules.ProblemWith(Settling((1, "ignore", "a")), PhaseName.Review, PatternStep.Triage, [1]));
        Assert.Contains("reason", RunRules.ProblemWith(Settling((1, "fix", " ")), PhaseName.Review, PatternStep.Triage, [1]));
    }

    private static FinishRun Planning(string outcome, params PlannedChild[] children) =>
        new(Guid.NewGuid(), Guid.NewGuid(), outcome, "The plan.", [], Children: children);

    private static readonly PlannedChild SettingsPage = new("Settings page", "The page and its route.");

    [Theory]
    [InlineData(PatternStep.Solo, "planned")]
    [InlineData(PatternStep.Synthesis, "planned")]
    [InlineData(PatternStep.Revision, "revised")]
    [InlineData(PatternStep.Revision, "agreed")]
    public void A_Run_writing_the_plan_lists_its_children(PatternStep step, string outcome)
    {
        Assert.Null(RunRules.ProblemWith(Planning(outcome, SettingsPage, new PlannedChild("Theme switch", "The switch.", BlockedBy: [1])), PhaseName.Plan, step));
    }

    [Fact]
    public void Only_a_Run_writing_the_plan_lists_children()
    {
        Assert.Equal("Only a Run writing the plan in the Plan Phase lists its children; finish this Run without `children`.",
            RunRules.ProblemWith(Planning("agrees", SettingsPage), PhaseName.Plan, PatternStep.Comment));
        Assert.NotNull(RunRules.ProblemWith(Planning("planned", SettingsPage), PhaseName.Plan, PatternStep.Panel));
        Assert.NotNull(RunRules.ProblemWith(Planning("specified", SettingsPage), PhaseName.Spec));
    }

    [Fact]
    public void A_plan_whose_children_block_each_other_in_a_cycle_is_refused_at_finish()
    {
        var cycle = Planning("planned", new PlannedChild("Settings page", "The page.", BlockedBy: [2]), new PlannedChild("Theme switch", "The switch.", BlockedBy: [1]));

        Assert.StartsWith("Children 1 and 2 block each other in a cycle", RunRules.ProblemWith(cycle, PhaseName.Plan, PatternStep.Synthesis));
    }

    private static FinishRun Proposing(string outcome, Proposals proposals) =>
        new(Guid.NewGuid(), Guid.NewGuid(), outcome, "The plan.", [], Proposals: proposals);

    private static readonly Proposals ADecisionAndATerm = new([SavedFiltersInStorage], [SavedFilter]);

    [Theory]
    [InlineData(PhaseName.Spec, PatternStep.Solo, "specified")]
    [InlineData(PhaseName.Plan, PatternStep.Solo, "planned")]
    [InlineData(PhaseName.Plan, PatternStep.Synthesis, "planned")]
    [InlineData(PhaseName.Plan, PatternStep.Revision, "revised")]
    public void Spec_and_a_Run_writing_the_plan_of_a_Project_keeping_Knowledge_propose_decisions_and_Terms(PhaseName phase, PatternStep step, string outcome)
    {
        Assert.Null(RunRules.ProblemWith(Proposing(outcome, ADecisionAndATerm), phase, step, keepsKnowledge: true));
    }

    [Fact]
    public void A_Planner_of_a_Panel_and_every_other_Run_propose_nothing()
    {
        const string ProposesNothing = "Only a Spec or a Run writing the plan proposes decisions and Terms; finish this Run without `proposals`.";

        Assert.Equal(ProposesNothing, RunRules.ProblemWith(Proposing("planned", ADecisionAndATerm), PhaseName.Plan, PatternStep.Panel, keepsKnowledge: true));
        Assert.Equal(ProposesNothing, RunRules.ProblemWith(Proposing("agrees", ADecisionAndATerm), PhaseName.Plan, PatternStep.Comment, keepsKnowledge: true));
        Assert.Equal(ProposesNothing, RunRules.ProblemWith(Proposing("implemented", ADecisionAndATerm), PhaseName.Implement, keepsKnowledge: true));
    }

    [Fact]
    public void A_Run_of_a_Project_keeping_no_Knowledge_proposes_nothing()
    {
        Assert.Equal("The Project keeps no Knowledge, so there is nowhere to propose decisions and Terms to; finish this Run without `proposals`.",
            RunRules.ProblemWith(Proposing("specified", ADecisionAndATerm), PhaseName.Spec));
        Assert.Null(RunRules.ProblemWith(Proposing("specified", new Proposals([], [])), PhaseName.Spec));
    }

    [Fact]
    public void A_proposal_missing_what_it_needs_is_refused_at_finish()
    {
        Assert.Equal($"Term 1 needs its definition, of 1 to {ProposalRules.LongestText} characters.",
            RunRules.ProblemWith(Proposing("specified", new Proposals(Terms: [SavedFilter with { Definition = "" }])), PhaseName.Spec, keepsKnowledge: true));
    }

    [Fact]
    public void A_finished_Runs_proposals_are_trimmed_and_none_are_kept_as_none()
    {
        var proposed = RunRules.ProposalsOf(Proposing("specified", new Proposals(Terms: [SavedFilter with { Name = " Saved filter " }])));

        Assert.Equal("Saved filter", proposed!.TermsProposed.Single().Name);
        Assert.Null(RunRules.ProposalsOf(Proposing("specified", new Proposals([], []))));
        Assert.Null(RunRules.ProposalsOf(Finishing()));
    }

    [Fact]
    public void A_finished_Runs_settlements_are_named_as_Sofa_names_them_in_the_order_of_their_Findings()
    {
        var settlements = RunRules.SettlementsOf(Settling((2, "Follow-Up", " Later. "), (1, "fix", "Now.")));

        Assert.Equal([new SettlementOfAFinding(1, "fix", "Now."), new SettlementOfAFinding(2, "follow-up", "Later.")], settlements);
        Assert.Null(RunRules.SettlementsOf(Finishing()));
    }

    [Fact]
    public void A_finished_Runs_children_are_trimmed_and_block_each_other_once_in_order()
    {
        var children = RunRules.ChildrenOf(Planning("planned",
            new PlannedChild(" Settings page ", " The page. ", [" Saves the theme "], [3, 1, 3])));

        var child = Assert.Single(children!);
        Assert.Equal(("Settings page", "The page."), (child.Title, child.Covers));
        Assert.Equal(["Saves the theme"], child.AcceptanceCriteria!);
        Assert.Equal([1, 3], child.BlockedBy!);
        Assert.Null(RunRules.ChildrenOf(Finishing()));
    }

    [Fact]
    public void A_Run_already_retried_says_by_which_Run_and_any_other_says_it_is_not_retried_as_it_is()
    {
        var finished = RunTests.Waiting();
        finished.StartOn(Guid.NewGuid(), RunTests.Haiku, DateTimeOffset.UnixEpoch);
        finished.Finish("specified", DateTimeOffset.UnixEpoch);
        var failed = RunTests.Waiting(retryLimit: 0);
        failed.StartOn(Guid.NewGuid(), RunTests.Haiku, DateTimeOffset.UnixEpoch);
        failed.Fail("killed", DateTimeOffset.UnixEpoch);
        var retry = failed.RetryForAUser(Guid.NewGuid(), DateTimeOffset.UnixEpoch)!;

        Assert.Equal("Only a Run that failed, was lost, was refused or was stopped is retried; this one is Finished.",
            RunRules.WhyItIsNotRetried(finished));
        Assert.Equal($"The Run was already retried, as Run {retry.Id}.", RunRules.WhyItIsNotRetried(failed));
    }
}
