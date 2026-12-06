using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class WorkItemFlowTests : TestWorkItems
{
    [Fact]
    public void A_delegated_Work_Item_enters_Triage_and_starts_its_Run()
    {
        var workItem = Opened(Ada);

        var steps = workItem.Begin(TheDefaultFlow, Now);

        Assert.Equal([new EnterPhase(PhaseName.Triage), new StartRunOf(PhaseName.Triage, UnderWay(workItem), Triager)], steps);
        Assert.Equal((WorkItemState.Running, PhaseName.Triage), (workItem.State, workItem.Phase));
        Assert.Equal(UnderWay(workItem), Assert.Single(workItem.Runs).RunId);
    }

    [Fact]
    public void A_Work_Item_no_User_delegated_waits_and_starts_nothing()
    {
        var workItem = Opened(delegatingUserId: null);

        Assert.Empty(workItem.Begin(TheDefaultFlow, Now));
        Assert.Equal((WorkItemState.AwaitsDelegation, (PhaseName?)null), (workItem.State, workItem.Phase));
    }

    [Fact]
    public void Triage_picking_Full_goes_on_to_Spec_and_reports_nothing()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);

        var steps = workItem.HearRunEnded(Finishing(workItem, "full"), TheDefaultFlow, Now);

        Assert.Equal([new EnterPhase(PhaseName.Spec), new StartRunOf(PhaseName.Spec, UnderWay(workItem), Lead)], steps);
        Assert.Equal((Track.Full, PhaseName.Spec), (workItem.Track, workItem.Phase));
        Assert.Equal(PhaseEndStanding.WentOn, Assert.Single(workItem.PhaseEnds).Standing);
    }

    [Fact]
    public void Triage_picking_Small_skips_Spec_and_leaves_Plan_Unverified_instead_of_waiting_for_approval()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);

        var toPlan = workItem.HearRunEnded(Finishing(workItem, "small"), TheDefaultFlow, Now);
        var planRun = UnderWay(workItem);
        var toImplement = workItem.HearRunEnded(Finishing(workItem, "planned"), TheDefaultFlow, Now);

        Assert.Equal([new EnterPhase(PhaseName.Plan), new StartRunOf(PhaseName.Plan, planRun, Lead)], toPlan);
        Assert.Equal(
            [
                new ReportPhase(PhaseName.Plan, planRun),
                new LeaveThePlansGate(planRun, PlanGateOutcome.WentOn, null, []),
                new EnterPhase(PhaseName.Implement),
                new StartRunOf(PhaseName.Implement, UnderWay(workItem), Builder),
            ],
            toImplement);
        var plan = workItem.PhaseEnds.Single(e => e.Phase == PhaseName.Plan);
        Assert.Equal((Gate.ReviewAfterwards, PhaseEndStanding.Unverified), (plan.Gate, plan.Standing));
        Assert.Equal(Track.Small, workItem.Track);
    }

    [Fact]
    public void A_specified_Spec_is_reported_and_waits_for_a_Users_approval_in_their_Inbox()
    {
        var workItem = StartedOnTheFullTrack();
        var specRun = UnderWay(workItem);

        var steps = workItem.HearRunEnded(Finishing(workItem, "specified"), TheDefaultFlow, Now);

        Assert.Equal(
            [new ReportPhase(PhaseName.Spec, specRun), new AwaitUser(specRun, WaitKind.Approval, "Its Spec waits for a User's approval.", workItem.RequestUrl)],
            steps);
        Assert.Equal(WorkItemState.AwaitsApproval, workItem.State);
        Assert.Empty(workItem.RunsUnderWay);
    }

    [Fact]
    public void Approving_the_Spec_settles_the_Inbox_item_and_goes_on_to_Plan()
    {
        var workItem = StartedOnTheFullTrack();
        var specRun = UnderWay(workItem);
        workItem.HearRunEnded(Finishing(workItem, "specified"), TheDefaultFlow, Now);

        var decision = workItem.Approve(PhaseName.Spec, Ada, Now, TheDefaultFlow);

        Assert.Null(decision.Refusal);
        Assert.Equal(
            [
                new FlowStep.StopAwaiting(specRun),
                new EnterPhase(PhaseName.Plan),
                new StartRunOf(PhaseName.Plan, PanelRunOf(workItem, SimplestPlanner), SimplestPlanner, PatternStep.Panel),
                new StartRunOf(PhaseName.Plan, PanelRunOf(workItem, RobustPlanner), RobustPlanner, PatternStep.Panel),
                new StartRunOf(PhaseName.Plan, PanelRunOf(workItem, ExperiencePlanner), ExperiencePlanner, PatternStep.Panel),
            ],
            decision.Steps);
        var spec = workItem.PhaseEnds.Single(e => e.Phase == PhaseName.Spec);
        Assert.Equal((PhaseEndStanding.Approved, Ada), (spec.Standing, spec.DecidedByUserId));
        Assert.Null(workItem.Waiting);
    }

    [Fact]
    public void Sending_the_Spec_back_keeps_the_comment_and_starts_a_new_Run_of_Spec()
    {
        var workItem = StartedOnTheFullTrack();
        var specRun = UnderWay(workItem);
        workItem.HearRunEnded(Finishing(workItem, "specified"), TheDefaultFlow, Now);

        var decision = workItem.SendBack(PhaseName.Spec, Ada, " Say what the toggle remembers. ", TheDefaultFlow, Now);

        Assert.Equal([new FlowStep.StopAwaiting(specRun), new StartRunOf(PhaseName.Spec, UnderWay(workItem), Lead)], decision.Steps);
        Assert.NotEqual(specRun, UnderWay(workItem));
        var spec = workItem.PhaseEnds.Single(e => e.Phase == PhaseName.Spec);
        Assert.Equal((PhaseEndStanding.SentBack, "Say what the toggle remembers."), (spec.Standing, spec.Comment));
    }

    [Fact]
    public void Sending_back_takes_a_comment_and_only_a_Phase_waiting_for_approval()
    {
        var workItem = StartedOnTheFullTrack();

        var whileRunning = workItem.SendBack(PhaseName.Spec, Ada, "Change it.", TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "specified"), TheDefaultFlow, Now);
        var withoutAComment = workItem.SendBack(PhaseName.Spec, Ada, " ", TheDefaultFlow, Now);
        var anotherPhase = workItem.Approve(PhaseName.Plan, Ada, Now, TheDefaultFlow);

        Assert.Equal("DEMO-1 has no Spec waiting for a User's approval.", whileRunning.Refusal);
        Assert.Equal("Sending a Phase back takes a comment saying what to change.", withoutAComment.Refusal);
        Assert.Equal("DEMO-1 has no Plan waiting for a User's approval.", anotherPhase.Refusal);
        Assert.Equal(WorkItemState.AwaitsApproval, workItem.State);
    }

    [Fact]
    public void Approving_a_Plan_left_Unverified_marks_it_looked_at_and_moves_nothing()
    {
        var workItem = ImplementedOnTheSmallTrack();

        var decision = workItem.Approve(PhaseName.Plan, Ada, Now, TheDefaultFlow);

        Assert.Equal((null, 0), (decision.Refusal, decision.Steps.Count));
        Assert.Equal(PhaseEndStanding.Verified, workItem.PhaseEnds.Single(e => e.Phase == PhaseName.Plan).Standing);
        Assert.Equal(WorkItemState.AwaitsPullRequest, workItem.State);
    }

    [Fact]
    public void A_Question_or_a_Runs_end_longer_than_a_Work_Item_keeps_why_is_cut_to_fit()
    {
        var asked = StartedOnTheFullTrack();
        var askedRun = UnderWay(asked);
        var goneWrong = StartedOnTheFullTrack();
        var goneWrongRun = UnderWay(goneWrong);

        asked.HearRunEnded(Asking(asked, Guid.NewGuid()) with { Question = new AskedQuestion(Guid.NewGuid(), new string('q', 2242)) }, TheDefaultFlow, Now);
        goneWrong.HearRunEnded(GoneWrong(goneWrong, RunState.Failed) with { Why = new string('w', 2242) }, TheDefaultFlow, Now);

        Assert.All([asked.Runs.Single(r => r.RunId == askedRun), goneWrong.Runs.Single(r => r.RunId == goneWrongRun)], run =>
        {
            Assert.Equal(WorkItemRules.LongestWhy, run.NeedsAUserBecause!.Length);
            Assert.EndsWith("…", run.NeedsAUserBecause);
        });
        Assert.StartsWith("Its Spec Run asked: qqq", asked.Runs.Single(r => r.RunId == askedRun).NeedsAUserBecause);
    }

    [Fact]
    public void A_Question_waits_for_its_answer_and_the_answer_starts_a_new_Run_of_the_same_Phase()
    {
        var workItem = StartedOnTheFullTrack();
        var asking = UnderWay(workItem);
        var questionId = Guid.NewGuid();

        var asked = workItem.HearRunEnded(Asking(workItem, questionId), TheDefaultFlow, Now);
        var otherAnswer = workItem.HearQuestionAnswered(Guid.NewGuid(), TheDefaultFlow, Now);
        var answered = workItem.HearQuestionAnswered(questionId, TheDefaultFlow, Now);

        Assert.Equal(WaitKind.Question, Assert.IsType<AwaitUser>(Assert.Single(asked)).Kind);
        Assert.Empty(otherAnswer);
        Assert.Equal([new FlowStep.StopAwaiting(questionId), new StartRunOf(PhaseName.Spec, UnderWay(workItem), Lead)], answered);
        Assert.NotEqual(asking, UnderWay(workItem));
        Assert.Equal((WorkItemState.Running, PhaseName.Spec), (workItem.State, workItem.Phase));
        Assert.Equal("Finished, asking a Question", workItem.Runs.Single(r => r.RunId == asking).EndedAs);
    }

    [Fact]
    public void A_failed_Run_retried_by_Execution_is_followed_by_its_retry()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        var failed = UnderWay(workItem);
        var retry = Guid.NewGuid();

        var steps = workItem.HearRunEnded(GoneWrong(workItem, RunState.Failed, retriedBy: retry), TheDefaultFlow, Now);

        Assert.Empty(steps);
        Assert.Equal((WorkItemState.Running, retry), (workItem.State, UnderWay(workItem)));
        Assert.Equal(failed, workItem.Runs.Single(r => r.RunId == retry).RetryOf);
    }

    [Fact]
    public void A_Run_gone_wrong_for_good_sends_the_Work_Item_to_its_delegating_Users_Inbox_until_a_Users_retry_ends()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        var refused = UnderWay(workItem);

        var goneWrong = workItem.HearRunEnded(GoneWrong(workItem, RunState.Refused), TheDefaultFlow, Now);
        var retry = Guid.NewGuid();
        var retried = workItem.HearRunEnded(
            new RunEnded(retry, workItem.WorkspaceId, workItem.Id, PhaseName.Triage, RunState.Finished, null, null, null, "full", null, RetryOf: refused),
            TheDefaultFlow, Now);

        var waiting = Assert.IsType<AwaitUser>(Assert.Single(goneWrong));
        Assert.Equal((refused, WaitKind.RunGoneWrong, "Its Triage Run ended Refused: Its container ended."), (waiting.WaitId, waiting.Kind, waiting.Why));
        Assert.Equal(new FlowStep.StopAwaiting(refused), retried[0]);
        Assert.Equal((Track.Full, PhaseName.Spec), (workItem.Track, workItem.Phase));
    }

    [Fact]
    public void A_Users_Retry_of_the_Run_gone_wrong_is_followed_as_soon_as_it_is_made()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        var refused = UnderWay(workItem);
        workItem.HearRunEnded(GoneWrong(workItem, RunState.Refused), TheDefaultFlow, Now);
        var retry = Guid.NewGuid();

        var steps = workItem.HearRetriedByAUser(new RunRetriedByAUser(retry, refused, workItem.WorkspaceId, workItem.Id, PhaseName.Triage, Ada, Now), Now);
        var ended = workItem.HearRunEnded(
            new RunEnded(retry, workItem.WorkspaceId, workItem.Id, PhaseName.Triage, RunState.Finished, null, null, null, "full", null, RetryOf: refused),
            TheDefaultFlow, Now);

        Assert.Equal([new FlowStep.StopAwaiting(refused)], steps);
        Assert.Equal([new EnterPhase(PhaseName.Spec), new StartRunOf(PhaseName.Spec, UnderWay(workItem), Lead)], ended);
        Assert.Equal(refused, workItem.Runs.Single(r => r.RunId == retry).RetryOf);
    }

    [Fact]
    public void A_Retry_of_a_Run_the_Work_Item_doesnt_wait_on_moves_nothing()
    {
        var workItem = StartedOnTheFullTrack();
        var specRun = UnderWay(workItem);

        var steps = workItem.HearRetriedByAUser(
            new RunRetriedByAUser(Guid.NewGuid(), Guid.NewGuid(), workItem.WorkspaceId, workItem.Id, PhaseName.Spec, Ada, Now), Now);

        Assert.Empty(steps);
        Assert.Equal((WorkItemState.Running, specRun), (workItem.State, UnderWay(workItem)));
    }

    [Fact]
    public void A_User_putting_a_Work_Item_on_the_Small_Track_during_Spec_leaves_its_Plan_to_be_reviewed_afterwards()
    {
        var workItem = StartedOnTheFullTrack();

        var changed = workItem.ChangeTrack(Track.Small);
        workItem.HearRunEnded(Finishing(workItem, "specified"), TheDefaultFlow, Now);
        workItem.Approve(PhaseName.Spec, Ada, Now, TheDefaultFlow);
        var planningRuns = workItem.RunsUnderWay.Select(r => (r.AgentId, r.Step)).ToList();
        var planned = workItem.HearRunEnded(Finishing(workItem, "planned"), TheDefaultFlow, Now);

        Assert.Null(changed.Refusal);
        Assert.Equal((Track.Small, true), (workItem.Track, workItem.TrackChosenByAUser));
        Assert.Equal([((Guid?)Lead, PatternStep.Solo)], planningRuns);
        Assert.Contains(new EnterPhase(PhaseName.Implement), planned);
        Assert.Equal(PhaseEndStanding.Unverified, workItem.PhaseEnds.Single(e => e.Phase == PhaseName.Plan).Standing);
    }

    [Fact]
    public void A_Track_a_User_chose_during_Triage_stands_over_Triages_Outcome()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);

        workItem.ChangeTrack(Track.Full);
        var steps = workItem.HearRunEnded(Finishing(workItem, "small"), TheDefaultFlow, Now);

        Assert.Equal(Track.Full, workItem.Track);
        Assert.Contains(new EnterPhase(PhaseName.Spec), steps);
    }

    [Fact]
    public void A_done_Work_Items_Track_no_longer_changes()
    {
        var workItem = ImplementedOnTheSmallTrack();
        workItem.Merge.HearPullRequest(OpenPullRequest with { State = PullRequestState.Merged }, Now);

        var changed = workItem.ChangeTrack(Track.Full);

        Assert.Equal("DEMO-1 is done; its Track no longer changes anything.", changed.Refusal);
        Assert.Equal(Track.Small, workItem.Track);
    }

    [Fact]
    public void The_end_of_a_Run_Flow_didnt_start_such_as_a_test_Run_moves_nothing()
    {
        var workItem = StartedOnTheFullTrack();
        var specRun = UnderWay(workItem);

        var steps = workItem.HearRunEnded(GoneWrong(workItem, RunState.Failed, runId: Guid.NewGuid()), TheDefaultFlow, Now);

        Assert.Empty(steps);
        Assert.Equal((WorkItemState.Running, specRun), (workItem.State, UnderWay(workItem)));
    }

    [Theory]
    [InlineData(null, PhaseName.Implement, Gate.Auto)]
    [InlineData(Track.Small, PhaseName.Plan, Gate.ReviewAfterwards)]
    [InlineData(Track.Full, PhaseName.Plan, Gate.Approve)]
    [InlineData(Track.Small, PhaseName.Spec, Gate.Approve)]
    public void The_Small_Track_turns_only_Plans_Approve_Gate_to_Review_afterwards(Track? track, PhaseName phase, Gate gate) =>
        Assert.Equal(gate, TheDefaultFlow.GateOf(phase, track));

    [Theory]
    [InlineData(PhaseName.Triage, Track.Full, PhaseName.Spec)]
    [InlineData(PhaseName.Triage, Track.Small, PhaseName.Plan)]
    [InlineData(PhaseName.Plan, Track.Small, PhaseName.Implement)]
    [InlineData(PhaseName.Implement, Track.Full, null)]
    public void The_next_Phase_follows_the_Flows_order_skipping_Spec_on_the_Small_Track(PhaseName from, Track track, PhaseName? next) =>
        Assert.Equal(next, TheDefaultFlow.After(from, track));
}
