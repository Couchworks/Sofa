using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;
using static Sofa.UnitTests.Flow.WorkItems.TestWorkItems;

namespace Sofa.UnitTests.Flow.WorkItems;

public class WorkItemDiscussionTests
{
    [Fact]
    public void A_Plans_Discussion_runs_at_most_two_rounds_unless_its_Project_says_otherwise()
    {
        Assert.Equal(2, TheDefaultFlow.PhaseOf(PhaseName.Plan).DiscussionRounds);
    }

    [Fact]
    public void The_Synthesis_starts_a_Discussion_round_in_which_every_Planner_comments_on_it_at_once()
    {
        var workItem = Synthesised(TheDefaultFlow);

        Assert.Equal((WorkItemState.Running, PatternStep.Comment), (workItem.State, workItem.Step));
        Assert.Equal([SimplestPlanner, RobustPlanner, ExperiencePlanner], workItem.RunsUnderWay.Select(r => r.AgentId!.Value));
        Assert.All(workItem.RunsUnderWay, run => Assert.Equal((PatternStep.Comment, 1), (run.Step, run.Round)));
        Assert.DoesNotContain(workItem.PhaseEnds, e => e.Phase == PhaseName.Plan);
    }

    [Fact]
    public void Every_Planner_agreeing_skips_the_revision_and_takes_the_Synthesis_to_the_Approve_Gate()
    {
        var workItem = Synthesised(TheDefaultFlow);
        var synthesis = workItem.Runs.Single(r => r.Step == PatternStep.Synthesis).RunId;

        var steps = Commenting(workItem, TheDefaultFlow, "agrees", "agrees", "agrees");

        Assert.Equal(
            [new ReportPhase(PhaseName.Plan, synthesis), new AwaitUser(synthesis, WaitKind.Approval, "Its Plan waits for a User's approval.", workItem.RequestUrl)],
            steps);
        var end = Assert.Single(workItem.PhaseEnds, e => e.Phase == PhaseName.Plan);
        Assert.Equal((synthesis, "planned", false), (end.RunId, end.Outcome, end.RanOutOfRounds));
        Assert.DoesNotContain(workItem.Runs, r => r.Step == PatternStep.Revision);
    }

    [Fact]
    public void An_objection_starts_the_Leads_revision_of_the_round_once_every_Planner_has_commented()
    {
        var workItem = Synthesised(TheDefaultFlow);

        var steps = Commenting(workItem, TheDefaultFlow, "agrees", "objects", "agrees");

        var revision = Assert.Single(workItem.RunsUnderWay);
        Assert.Equal([new StartRunOf(PhaseName.Plan, revision.RunId, Lead, PatternStep.Revision, Round: 1)], steps);
        Assert.Equal(PatternStep.Revision, workItem.Step);
    }

    [Fact]
    public void The_Lead_ending_its_revision_agreed_ends_the_Discussion_its_revision_the_plan_at_the_Gate()
    {
        var workItem = Synthesised(TheDefaultFlow);
        Commenting(workItem, TheDefaultFlow, "objects", "agrees", "agrees");
        var revision = UnderWay(workItem)!.Value;

        var steps = workItem.HearRunEnded(Finishing(workItem, revision, "agreed"), TheDefaultFlow, Now);

        Assert.Equal(
            [new ReportPhase(PhaseName.Plan, revision), new AwaitUser(revision, WaitKind.Approval, "Its Plan waits for a User's approval.", workItem.RequestUrl)],
            steps);
        var end = Assert.Single(workItem.PhaseEnds, e => e.Phase == PhaseName.Plan);
        Assert.Equal((revision, "planned", false), (end.RunId, end.Outcome, end.RanOutOfRounds));
    }

    [Fact]
    public void The_Lead_ending_its_revision_revised_starts_the_next_round_of_comments()
    {
        var workItem = Synthesised(TheDefaultFlow);
        Commenting(workItem, TheDefaultFlow, "objects", "agrees", "agrees");

        var steps = workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem)!.Value, "revised"), TheDefaultFlow, Now);

        Assert.Equal(3, steps.Count);
        Assert.All(workItem.RunsUnderWay, run => Assert.Equal((PatternStep.Comment, 2), (run.Step, run.Round)));
        Assert.Equal([SimplestPlanner, RobustPlanner, ExperiencePlanner], workItem.RunsUnderWay.Select(r => r.AgentId!.Value));
    }

    [Fact]
    public void Running_out_of_rounds_takes_the_last_revision_to_the_Gate_marked_so_with_its_objections_open()
    {
        var workItem = Synthesised(TheDefaultFlow);
        Commenting(workItem, TheDefaultFlow, "objects", "agrees", "agrees");
        workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem)!.Value, "revised"), TheDefaultFlow, Now);
        Commenting(workItem, TheDefaultFlow, "objects", "objects", "agrees");
        var lastRevision = UnderWay(workItem)!.Value;

        var steps = workItem.HearRunEnded(Finishing(workItem, lastRevision, "revised"), TheDefaultFlow, Now);

        var why = "Its Plan waits for a User's approval, its Discussion having run out of rounds with 2 objections open.";
        Assert.Equal([new ReportPhase(PhaseName.Plan, lastRevision), new AwaitUser(lastRevision, WaitKind.Approval, why, workItem.RequestUrl)], steps);
        var end = Assert.Single(workItem.PhaseEnds, e => e.Phase == PhaseName.Plan);
        Assert.Equal((lastRevision, true), (end.RunId, end.RanOutOfRounds));
        Assert.Equal(2, workItem.Runs.Count(r => r is { Step: PatternStep.Revision }));
    }

    [Fact]
    public void A_Discussion_of_one_round_runs_out_after_its_first_revision()
    {
        var oneRound = DiscussingFor(1);
        var workItem = Synthesised(oneRound);
        Commenting(workItem, oneRound, "objects", "agrees", "agrees");

        workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem)!.Value, "revised"), oneRound, Now);

        Assert.Equal(WorkItemState.AwaitsApproval, workItem.State);
        Assert.True(Assert.Single(workItem.PhaseEnds, e => e.Phase == PhaseName.Plan).RanOutOfRounds);
    }

    [Fact]
    public void A_Discussion_of_no_rounds_takes_the_Synthesis_straight_to_the_Gate()
    {
        var noRounds = DiscussingFor(0);

        var workItem = Synthesised(noRounds);

        Assert.Equal(WorkItemState.AwaitsApproval, workItem.State);
        Assert.Equal(workItem.Runs.Single(r => r.Step == PatternStep.Synthesis).RunId, Assert.Single(workItem.PhaseEnds, e => e.Phase == PhaseName.Plan).RunId);
    }

    [Fact]
    public void A_comment_ending_with_an_Outcome_of_no_comment_goes_wrong()
    {
        var workItem = Synthesised(TheDefaultFlow);

        Commenting(workItem, TheDefaultFlow, "planned", "agrees", "agrees");

        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.RunGoneWrong), (workItem.State, workItem.WaitingFor));
    }

    [Fact]
    public void A_Planner_whose_Panel_Run_was_gone_on_without_isnt_asked_to_comment()
    {
        var workItem = InPlansPanel();
        var (simplest, robust, experience) = (PanelRunOf(workItem, SimplestPlanner), PanelRunOf(workItem, RobustPlanner), PanelRunOf(workItem, ExperiencePlanner));
        workItem.HearRunEnded(GoneWrongFor(workItem, robust, RunState.Lost), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, simplest, "planned"), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, experience, "planned"), TheDefaultFlow, Now);
        workItem.GoOnWithout(robust, TheDefaultFlow, Now);

        workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem)!.Value, "planned"), TheDefaultFlow, Now);

        Assert.Equal([SimplestPlanner, ExperiencePlanner], workItem.RunsUnderWay.Select(r => r.AgentId!.Value));
    }

    [Fact]
    public void Going_on_without_a_comment_gone_wrong_lets_the_others_settle_the_round()
    {
        var workItem = Synthesised(TheDefaultFlow);
        var robust = workItem.RunsUnderWay.Single(r => r.AgentId == RobustPlanner).RunId;
        workItem.HearRunEnded(GoneWrongFor(workItem, robust, RunState.Lost), TheDefaultFlow, Now);
        Commenting(workItem, TheDefaultFlow, "agrees", "agrees");

        var decision = workItem.GoOnWithout(robust, TheDefaultFlow, Now);

        Assert.Null(decision.Refusal);
        Assert.Equal(WorkItemState.AwaitsApproval, workItem.State);
    }

    [Fact]
    public void Sending_a_discussed_plan_back_starts_a_new_revision_whose_end_goes_to_the_Gate_without_another_round()
    {
        var workItem = Synthesised(TheDefaultFlow);
        Commenting(workItem, TheDefaultFlow, "objects", "agrees", "agrees");
        workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem)!.Value, "agreed"), TheDefaultFlow, Now);
        var firstRevision = workItem.Waiting!.WaitId;

        var decision = workItem.SendBack(PhaseName.Plan, Ada, "Keep the filter above the list.", TheDefaultFlow, Now);
        var rewritten = UnderWay(workItem)!.Value;
        var steps = workItem.HearRunEnded(Finishing(workItem, rewritten, "revised"), TheDefaultFlow, Now);

        Assert.Equal([new FlowStep.StopAwaiting(firstRevision), new StartRunOf(PhaseName.Plan, rewritten, Lead, PatternStep.Revision, Round: 1)], decision.Steps);
        Assert.Equal(
            [new ReportPhase(PhaseName.Plan, rewritten), new AwaitUser(rewritten, WaitKind.Approval, "Its Plan waits for a User's approval.", workItem.RequestUrl)],
            steps);
        Assert.False(workItem.PhaseEnds.Last().RanOutOfRounds);
    }

    [Fact]
    public void Sending_a_Synthesis_back_starts_a_new_Synthesis_whose_end_goes_to_the_Gate_without_a_Discussion()
    {
        var workItem = Synthesised(TheDefaultFlow);
        Commenting(workItem, TheDefaultFlow, "agrees", "agrees", "agrees");

        workItem.SendBack(PhaseName.Plan, Ada, "Keep the filter above the list.", TheDefaultFlow, Now);
        var resynthesised = UnderWay(workItem)!.Value;
        workItem.HearRunEnded(Finishing(workItem, resynthesised, "planned"), TheDefaultFlow, Now);

        Assert.Equal((WorkItemState.AwaitsApproval, resynthesised), (workItem.State, workItem.Waiting!.WaitId));
    }
}
