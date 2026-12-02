using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;
using static Sofa.UnitTests.Flow.WorkItems.TestWorkItems;

namespace Sofa.UnitTests.Flow.WorkItems;

public class PanelFlowTests
{
    [Fact]
    public void Plan_on_the_Full_Track_starts_a_Run_of_every_Planner_of_its_Panel_at_once()
    {
        var workItem = InPlansPanel();

        Assert.Equal((WorkItemState.Running, PhaseName.Plan, PatternStep.Panel), (workItem.State, workItem.Phase, workItem.Step));
        Assert.Equal([SimplestPlanner, RobustPlanner, ExperiencePlanner], workItem.RunsUnderWay.Select(r => r.AgentId!.Value));
        Assert.All(workItem.RunsUnderWay, run => Assert.Equal(PatternStep.Panel, run.Step));
    }

    [Fact]
    public void The_Panel_goes_on_to_the_Leads_Synthesis_only_once_every_Planners_Run_has_finished()
    {
        var workItem = InPlansPanel();
        var (simplest, robust, experience) = (PanelRunOf(workItem, SimplestPlanner), PanelRunOf(workItem, RobustPlanner), PanelRunOf(workItem, ExperiencePlanner));

        var first = workItem.HearRunEnded(Finishing(workItem, robust, "planned"), TheDefaultFlow, Now);
        var second = workItem.HearRunEnded(Finishing(workItem, simplest, "planned"), TheDefaultFlow, Now);
        var last = workItem.HearRunEnded(Finishing(workItem, experience, "planned"), TheDefaultFlow, Now);

        Assert.Empty(first);
        Assert.Empty(second);
        Assert.Equal([new StartRunOf(PhaseName.Plan, UnderWay(workItem)!.Value, Lead, PatternStep.Synthesis)], last);
        Assert.Equal((PatternStep.Synthesis, WorkItemState.Running), (workItem.Step, workItem.State));
        Assert.DoesNotContain(workItem.PhaseEnds, e => e.Phase == PhaseName.Plan);
    }

    [Fact]
    public void Without_a_Discussion_the_Synthesis_ends_the_Plan_reported_from_its_Run_and_waiting_at_the_Approve_Gate()
    {
        var undiscussed = DiscussingFor(0);
        var workItem = InPlansPanel();
        foreach (var planner in workItem.RunsUnderWay.ToList())
        {
            workItem.HearRunEnded(Finishing(workItem, planner.RunId, "planned"), undiscussed, Now);
        }

        var synthesis = UnderWay(workItem)!.Value;
        var steps = workItem.HearRunEnded(Finishing(workItem, synthesis, "planned"), undiscussed, Now);

        Assert.Equal(
            [new ReportPhase(PhaseName.Plan, synthesis), new AwaitUser(synthesis, WaitKind.Approval, "Its Plan waits for a User's approval.", workItem.RequestUrl)],
            steps);
        Assert.Equal(synthesis, Assert.Single(workItem.PhaseEnds, e => e.Phase == PhaseName.Plan).RunId);
    }

    [Fact]
    public void Sending_the_Plan_back_starts_only_a_new_Synthesis_which_reads_the_Panels_plans_again()
    {
        var undiscussed = DiscussingFor(0);
        var workItem = InPlansPanel();
        foreach (var planner in workItem.RunsUnderWay.ToList())
        {
            workItem.HearRunEnded(Finishing(workItem, planner.RunId, "planned"), undiscussed, Now);
        }

        workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem)!.Value, "planned"), undiscussed, Now);
        var synthesis = workItem.Waiting!.WaitId;

        var decision = workItem.SendBack(PhaseName.Plan, Ada, "Keep the filter above the list.", undiscussed, Now);

        Assert.Equal(
            [new FlowStep.StopAwaiting(synthesis), new StartRunOf(PhaseName.Plan, UnderWay(workItem)!.Value, Lead, PatternStep.Synthesis)],
            decision.Steps);
    }

    [Fact]
    public void A_Planners_Run_failed_and_retried_by_Execution_is_followed_by_its_retry_within_the_Panel()
    {
        var workItem = InPlansPanel();
        var robust = PanelRunOf(workItem, RobustPlanner);
        var retry = Guid.NewGuid();

        var steps = workItem.HearRunEnded(GoneWrongFor(workItem, robust, RunState.Failed, retriedBy: retry), TheDefaultFlow, Now);

        Assert.Empty(steps);
        var followed = workItem.RunsUnderWay.Single(r => r.RunId == retry);
        Assert.Equal((RobustPlanner, PatternStep.Panel, robust), (followed.AgentId!.Value, followed.Step, followed.RetryOf!.Value));
        Assert.Equal(3, workItem.RunsUnderWay.Count);
    }

    [Fact]
    public void A_Planners_Run_gone_wrong_for_good_waits_for_a_User_once_the_rest_of_the_Panel_has_ended()
    {
        var workItem = InPlansPanel();
        var (simplest, robust, experience) = (PanelRunOf(workItem, SimplestPlanner), PanelRunOf(workItem, RobustPlanner), PanelRunOf(workItem, ExperiencePlanner));

        var goneWrong = workItem.HearRunEnded(GoneWrongFor(workItem, robust, RunState.Lost), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, simplest, "planned"), TheDefaultFlow, Now);
        var restEnded = workItem.HearRunEnded(Finishing(workItem, experience, "planned"), TheDefaultFlow, Now);

        Assert.Empty(goneWrong);
        var waiting = Assert.IsType<AwaitUser>(Assert.Single(restEnded));
        Assert.Equal((robust, WaitKind.RunGoneWrong), (waiting.WaitId, waiting.Kind));
        Assert.Equal((WorkItemState.AwaitsUser, true), (workItem.State, workItem.Waiting!.MayGoOnWithoutIt));
    }

    [Fact]
    public void Going_on_without_a_Planners_Run_gone_wrong_starts_the_Synthesis_from_the_plans_that_finished()
    {
        var workItem = InPlansPanel();
        var (simplest, robust, experience) = (PanelRunOf(workItem, SimplestPlanner), PanelRunOf(workItem, RobustPlanner), PanelRunOf(workItem, ExperiencePlanner));
        workItem.HearRunEnded(GoneWrongFor(workItem, robust, RunState.Lost), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, simplest, "planned"), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, experience, "planned"), TheDefaultFlow, Now);

        var decision = workItem.GoOnWithout(robust, TheDefaultFlow, Now);

        Assert.Null(decision.Refusal);
        Assert.Equal(
            [new FlowStep.StopAwaiting(robust), new StartRunOf(PhaseName.Plan, UnderWay(workItem)!.Value, Lead, PatternStep.Synthesis)],
            decision.Steps);
        Assert.True(workItem.Runs.Single(r => r.RunId == robust).GoneOnWithout);
    }

    [Fact]
    public void A_Panel_with_fewer_than_two_finished_plans_isnt_gone_on_without_only_retried()
    {
        var workItem = InPlansPanel();
        var (simplest, robust, experience) = (PanelRunOf(workItem, SimplestPlanner), PanelRunOf(workItem, RobustPlanner), PanelRunOf(workItem, ExperiencePlanner));
        workItem.HearRunEnded(GoneWrongFor(workItem, robust, RunState.Lost), TheDefaultFlow, Now);
        workItem.HearRunEnded(GoneWrongFor(workItem, simplest, RunState.Refused), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, experience, "planned"), TheDefaultFlow, Now);

        var decision = workItem.GoOnWithout(simplest, TheDefaultFlow, Now);

        Assert.False(workItem.Waiting!.MayGoOnWithoutIt);
        Assert.Equal("DEMO-1 goes on without a Run of its Panel only while at least two of the Panel's Runs finished.", decision.Refusal);
        Assert.Equal(WorkItemState.AwaitsUser, workItem.State);
    }

    [Fact]
    public void Two_Planners_Runs_gone_wrong_wait_for_a_User_one_after_the_other_in_the_Panels_order()
    {
        var workItem = InPlansPanel();
        var (simplest, robust, experience) = (PanelRunOf(workItem, SimplestPlanner), PanelRunOf(workItem, RobustPlanner), PanelRunOf(workItem, ExperiencePlanner));
        workItem.HearRunEnded(GoneWrongFor(workItem, robust, RunState.Lost), TheDefaultFlow, Now);
        workItem.HearRunEnded(GoneWrongFor(workItem, simplest, RunState.Lost), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, experience, "planned"), TheDefaultFlow, Now);
        var firstWait = workItem.Waiting!;
        var retry = Guid.NewGuid();

        workItem.HearRetriedByAUser(new RunRetriedByAUser(retry, simplest, workItem.WorkspaceId, workItem.Id, PhaseName.Plan, Ada, Now), Now);
        var retried = workItem.HearRunEnded(Finishing(workItem, retry, "planned"), TheDefaultFlow, Now);

        Assert.Equal((simplest, false), (firstWait.WaitId, firstWait.MayGoOnWithoutIt));
        Assert.Equal(robust, Assert.IsType<AwaitUser>(Assert.Single(retried)).WaitId);
        Assert.True(workItem.Waiting!.MayGoOnWithoutIt);
    }

    [Fact]
    public void A_Users_Retry_of_a_Planners_Run_gone_wrong_the_Work_Item_doesnt_wait_on_yet_is_followed_and_waited_for()
    {
        var workItem = InPlansPanel();
        var (simplest, robust, experience) = (PanelRunOf(workItem, SimplestPlanner), PanelRunOf(workItem, RobustPlanner), PanelRunOf(workItem, ExperiencePlanner));
        workItem.HearRunEnded(GoneWrongFor(workItem, robust, RunState.Lost), TheDefaultFlow, Now);
        workItem.HearRunEnded(GoneWrongFor(workItem, simplest, RunState.Lost), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, experience, "planned"), TheDefaultFlow, Now);
        var retryOfRobust = Guid.NewGuid();

        var retriedWhileWaitingOnSimplest = workItem.HearRetriedByAUser(
            new RunRetriedByAUser(retryOfRobust, robust, workItem.WorkspaceId, workItem.Id, PhaseName.Plan, Ada, Now), Now);
        var goingOnWithoutSimplest = workItem.GoOnWithout(simplest, TheDefaultFlow, Now);

        Assert.Empty(retriedWhileWaitingOnSimplest);
        Assert.Equal("DEMO-1 goes on without a Run of its Panel only while at least two of the Panel's Runs finished.", goingOnWithoutSimplest.Refusal);
        var retryOfSimplest = Guid.NewGuid();
        Assert.Equal([new FlowStep.StopAwaiting(simplest)],
            workItem.HearRetriedByAUser(new RunRetriedByAUser(retryOfSimplest, simplest, workItem.WorkspaceId, workItem.Id, PhaseName.Plan, Ada, Now), Now));
        Assert.Empty(workItem.HearRunEnded(Finishing(workItem, retryOfSimplest, "planned"), TheDefaultFlow, Now));
        var synthesisStarted = workItem.HearRunEnded(Finishing(workItem, retryOfRobust, "planned"), TheDefaultFlow, Now);
        Assert.Equal([new StartRunOf(PhaseName.Plan, UnderWay(workItem)!.Value, Lead, PatternStep.Synthesis)], synthesisStarted);
        Assert.Equal((WorkItemState.Running, PatternStep.Synthesis), (workItem.State, workItem.Step));
    }

    [Fact]
    public void A_Synthesis_gone_wrong_is_only_retried_never_gone_on_without()
    {
        var workItem = InPlansPanel();
        foreach (var planner in workItem.RunsUnderWay.ToList())
        {
            workItem.HearRunEnded(Finishing(workItem, planner.RunId, "planned"), TheDefaultFlow, Now);
        }

        var synthesis = UnderWay(workItem)!.Value;
        workItem.HearRunEnded(GoneWrongFor(workItem, synthesis, RunState.Lost), TheDefaultFlow, Now);

        var decision = workItem.GoOnWithout(synthesis, TheDefaultFlow, Now);

        Assert.False(workItem.Waiting!.MayGoOnWithoutIt);
        Assert.Equal("DEMO-1 goes on without a Run only of a Panel or of a Discussion's comments; Retry its Plan Run instead.", decision.Refusal);
    }

    [Fact]
    public void A_Planner_asking_a_Question_waits_for_its_answer_once_the_Panel_has_ended_and_the_answer_starts_that_Planner_again()
    {
        var workItem = InPlansPanel();
        var (simplest, robust, experience) = (PanelRunOf(workItem, SimplestPlanner), PanelRunOf(workItem, RobustPlanner), PanelRunOf(workItem, ExperiencePlanner));
        var questionId = Guid.NewGuid();

        var asked = workItem.HearRunEnded(AskingFrom(workItem, robust, questionId), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, simplest, "planned"), TheDefaultFlow, Now);
        var restEnded = workItem.HearRunEnded(Finishing(workItem, experience, "planned"), TheDefaultFlow, Now);
        var answered = workItem.HearQuestionAnswered(questionId, TheDefaultFlow, Now);
        var again = UnderWay(workItem)!.Value;
        var replanned = workItem.HearRunEnded(Finishing(workItem, again, "planned"), TheDefaultFlow, Now);

        Assert.Empty(asked);
        var waiting = Assert.IsType<AwaitUser>(Assert.Single(restEnded));
        Assert.Equal((questionId, WaitKind.Question), (waiting.WaitId, waiting.Kind));
        Assert.Equal([new FlowStep.StopAwaiting(questionId), new StartRunOf(PhaseName.Plan, again, RobustPlanner, PatternStep.Panel)], answered);
        Assert.Equal([new StartRunOf(PhaseName.Plan, UnderWay(workItem)!.Value, Lead, PatternStep.Synthesis)], replanned);
    }

    [Fact]
    public void A_Planners_Question_answered_before_the_Panel_ended_starts_that_Planner_again_once_it_has()
    {
        var workItem = InPlansPanel();
        var (simplest, robust, experience) = (PanelRunOf(workItem, SimplestPlanner), PanelRunOf(workItem, RobustPlanner), PanelRunOf(workItem, ExperiencePlanner));
        var questionId = Guid.NewGuid();

        workItem.HearRunEnded(AskingFrom(workItem, robust, questionId), TheDefaultFlow, Now);
        var answeredEarly = workItem.HearQuestionAnswered(questionId, TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, simplest, "planned"), TheDefaultFlow, Now);
        var restEnded = workItem.HearRunEnded(Finishing(workItem, experience, "planned"), TheDefaultFlow, Now);

        Assert.Empty(answeredEarly);
        Assert.Equal([new StartRunOf(PhaseName.Plan, UnderWay(workItem)!.Value, RobustPlanner, PatternStep.Panel)], restEnded);
        Assert.Equal(WorkItemState.Running, workItem.State);
    }

    [Fact]
    public void The_end_of_a_Panels_Run_heard_twice_moves_nothing_the_second_time()
    {
        var workItem = InPlansPanel();
        var robust = PanelRunOf(workItem, RobustPlanner);

        workItem.HearRunEnded(Finishing(workItem, robust, "planned"), TheDefaultFlow, Now);
        var again = workItem.HearRunEnded(Finishing(workItem, robust, "planned"), TheDefaultFlow, Now);

        Assert.Empty(again);
        Assert.Equal(2, workItem.RunsUnderWay.Count);
    }

    [Fact]
    public void A_Panel_Phase_whose_Project_has_fewer_than_two_Planners_runs_Solo_with_its_Lead()
    {
        var withOnePlanner = new FlowOfAProject(
        [
            new PhaseInFlow(PhaseName.Triage, 0, Gate.Auto, Triager),
            new PhaseInFlow(PhaseName.Plan, 2, Gate.Approve, Lead, Pattern.Panel, [SimplestPlanner]),
        ]);
        var workItem = Opened(Ada);
        workItem.Begin(withOnePlanner, Now);

        workItem.HearRunEnded(Finishing(workItem, "full"), withOnePlanner, Now);

        Assert.Equal(((Guid?)Lead, PatternStep.Solo), (workItem.RunsUnderWay.Single().AgentId, workItem.Step));
    }
}
