using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class WorkItemFlowTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Ada = Guid.NewGuid();
    private static readonly Guid Triager = Guid.NewGuid();
    private static readonly Guid Lead = Guid.NewGuid();
    private static readonly Guid Builder = Guid.NewGuid();
    private static readonly Guid SimplestPlanner = Guid.NewGuid();
    private static readonly Guid RobustPlanner = Guid.NewGuid();
    private static readonly Guid ExperiencePlanner = Guid.NewGuid();

    private static readonly FlowOfAProject TheDefaultFlow = new(
    [
        new PhaseInFlow(PhaseName.Triage, 0, Gate.Auto, Triager),
        new PhaseInFlow(PhaseName.Spec, 1, Gate.Approve, Lead),
        new PhaseInFlow(PhaseName.Plan, 2, Gate.Approve, Lead, Pattern.Panel, [SimplestPlanner, RobustPlanner, ExperiencePlanner]),
        new PhaseInFlow(PhaseName.Implement, 3, Gate.Auto, Builder),
    ]);

    private static readonly WorkItemPullRequest OpenPullRequest = new("acme/demo", 7, "https://github.com/acme/demo/pull/7", PullRequestState.Open, IntoDefaultBranch: true);

    private static WorkItem Opened(Guid? delegatingUserId) => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        Number = 1,
        Key = "DEMO-1",
        Title = "Add a dark mode toggle",
        RequestId = Guid.NewGuid(),
        RequestRepository = "acme/demo",
        RequestNumber = 12,
        RequestUrl = "https://github.com/acme/demo/issues/12",
        DelegatingUserId = delegatingUserId,
        OpenedAt = Now,
    };

    private static RunEnded Finishing(WorkItem workItem, string outcome) =>
        new(UnderWay(workItem)!.Value, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, RunState.Finished, null, null, null, outcome, null);

    private static RunEnded Asking(WorkItem workItem, Guid questionId) =>
        new(UnderWay(workItem)!.Value, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, RunState.Finished, null, null, null, null,
            new AskedQuestion(questionId, "Should the toggle follow the system setting by default?"));

    private static RunEnded GoneWrong(WorkItem workItem, RunState state, Guid? retriedBy = null, Guid? retryOf = null, Guid? runId = null) =>
        new(runId ?? UnderWay(workItem)!.Value, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, state, "Its container ended.",
            state == RunState.Refused ? RefusedAs.AgentNotRegistered : null, retriedBy, null, null, retryOf);

    private static Guid? UnderWay(WorkItem workItem) => workItem.RunsUnderWay.SingleOrDefault()?.RunId;

    private static RunEnded Finishing(WorkItem workItem, Guid runId, string outcome) =>
        new(runId, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, RunState.Finished, null, null, null, outcome, null);

    private static RunEnded GoneWrongFor(WorkItem workItem, Guid runId, RunState state, Guid? retriedBy = null) =>
        new(runId, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, state, "Its container ended.", null, retriedBy, null, null);

    private static RunEnded AskingFrom(WorkItem workItem, Guid runId, Guid questionId) =>
        new(runId, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, RunState.Finished, null, null, null, null,
            new AskedQuestion(questionId, "Which list should the filter apply to?"));

    private static WorkItem InPlansPanel()
    {
        var workItem = StartedOnTheFullTrack();
        workItem.HearRunEnded(Finishing(workItem, "specified"), TheDefaultFlow, Now);
        workItem.Approve(PhaseName.Spec, Ada, Now, TheDefaultFlow);
        return workItem;
    }

    private static Guid PanelRunOf(WorkItem workItem, Guid agentId) =>
        workItem.RunsUnderWay.Single(r => r.AgentId == agentId).RunId;

    private static WorkItem StartedOnTheFullTrack()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "full"), TheDefaultFlow, Now);
        return workItem;
    }

    private static WorkItem ImplementedOnTheSmallTrack()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "small"), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "planned"), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "implemented"), TheDefaultFlow, Now);
        return workItem;
    }

    [Fact]
    public void A_delegated_Work_Item_enters_Triage_and_starts_its_Run()
    {
        var workItem = Opened(Ada);

        var steps = workItem.Begin(TheDefaultFlow, Now);

        Assert.Equal([new EnterPhase(PhaseName.Triage), new StartRunOf(PhaseName.Triage, UnderWay(workItem)!.Value, Triager)], steps);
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

        Assert.Equal([new EnterPhase(PhaseName.Spec), new StartRunOf(PhaseName.Spec, UnderWay(workItem)!.Value, Lead)], steps);
        Assert.Equal((Track.Full, PhaseName.Spec), (workItem.Track, workItem.Phase));
        Assert.Equal(PhaseEndStanding.WentOn, Assert.Single(workItem.PhaseEnds).Standing);
    }

    [Fact]
    public void Triage_picking_Small_skips_Spec_and_leaves_Plan_Unverified_instead_of_waiting_for_approval()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);

        var toPlan = workItem.HearRunEnded(Finishing(workItem, "small"), TheDefaultFlow, Now);
        var planRun = UnderWay(workItem)!.Value;
        var toImplement = workItem.HearRunEnded(Finishing(workItem, "planned"), TheDefaultFlow, Now);

        Assert.Equal([new EnterPhase(PhaseName.Plan), new StartRunOf(PhaseName.Plan, planRun, Lead)], toPlan);
        Assert.Equal(
            [new ReportPhase(PhaseName.Plan, planRun), new EnterPhase(PhaseName.Implement), new StartRunOf(PhaseName.Implement, UnderWay(workItem)!.Value, Builder)],
            toImplement);
        var plan = workItem.PhaseEnds.Single(e => e.Phase == PhaseName.Plan);
        Assert.Equal((Gate.ReviewAfterwards, PhaseEndStanding.Unverified), (plan.Gate, plan.Standing));
        Assert.Equal(Track.Small, workItem.Track);
    }

    [Fact]
    public void A_specified_Spec_is_reported_and_waits_for_a_Users_approval_in_their_Inbox()
    {
        var workItem = StartedOnTheFullTrack();
        var specRun = UnderWay(workItem)!.Value;

        var steps = workItem.HearRunEnded(Finishing(workItem, "specified"), TheDefaultFlow, Now);

        Assert.Equal(
            [new ReportPhase(PhaseName.Spec, specRun), new AwaitUser(specRun, WaitKind.Approval, "Its Spec waits for a User's approval.", workItem.RequestUrl)],
            steps);
        Assert.Equal((WorkItemState.AwaitsApproval, (Guid?)null), (workItem.State, UnderWay(workItem)));
    }

    [Fact]
    public void Approving_the_Spec_settles_the_Inbox_item_and_goes_on_to_Plan()
    {
        var workItem = StartedOnTheFullTrack();
        var specRun = UnderWay(workItem)!.Value;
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
        var specRun = UnderWay(workItem)!.Value;
        workItem.HearRunEnded(Finishing(workItem, "specified"), TheDefaultFlow, Now);

        var decision = workItem.SendBack(PhaseName.Spec, Ada, " Say what the toggle remembers. ", TheDefaultFlow, Now);

        Assert.Equal([new FlowStep.StopAwaiting(specRun), new StartRunOf(PhaseName.Spec, UnderWay(workItem)!.Value, Lead)], decision.Steps);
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
    public void A_Question_waits_for_its_answer_and_the_answer_starts_a_new_Run_of_the_same_Phase()
    {
        var workItem = StartedOnTheFullTrack();
        var asking = UnderWay(workItem)!.Value;
        var questionId = Guid.NewGuid();

        var asked = workItem.HearRunEnded(Asking(workItem, questionId), TheDefaultFlow, Now);
        var otherAnswer = workItem.HearQuestionAnswered(Guid.NewGuid(), TheDefaultFlow, Now);
        var answered = workItem.HearQuestionAnswered(questionId, TheDefaultFlow, Now);

        Assert.Equal(WaitKind.Question, Assert.IsType<AwaitUser>(Assert.Single(asked)).Kind);
        Assert.Empty(otherAnswer);
        Assert.Equal([new FlowStep.StopAwaiting(questionId), new StartRunOf(PhaseName.Spec, UnderWay(workItem)!.Value, Lead)], answered);
        Assert.NotEqual(asking, UnderWay(workItem));
        Assert.Equal((WorkItemState.Running, PhaseName.Spec), (workItem.State, workItem.Phase));
        Assert.Equal("Finished, asking a Question", workItem.Runs.Single(r => r.RunId == asking).EndedAs);
    }

    [Fact]
    public void A_failed_Run_retried_by_Execution_is_followed_by_its_retry()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        var failed = UnderWay(workItem)!.Value;
        var retry = Guid.NewGuid();

        var steps = workItem.HearRunEnded(GoneWrong(workItem, RunState.Failed, retriedBy: retry), TheDefaultFlow, Now);

        Assert.Empty(steps);
        Assert.Equal((WorkItemState.Running, retry), (workItem.State, UnderWay(workItem)!.Value));
        Assert.Equal(failed, workItem.Runs.Single(r => r.RunId == retry).RetryOf);
    }

    [Fact]
    public void A_Run_gone_wrong_for_good_sends_the_Work_Item_to_its_delegating_Users_Inbox_until_a_Users_retry_ends()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        var refused = UnderWay(workItem)!.Value;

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
        var refused = UnderWay(workItem)!.Value;
        workItem.HearRunEnded(GoneWrong(workItem, RunState.Refused), TheDefaultFlow, Now);
        var retry = Guid.NewGuid();

        var steps = workItem.HearRetriedByAUser(new RunRetriedByAUser(retry, refused, workItem.WorkspaceId, workItem.Id, PhaseName.Triage, Ada, Now), Now);
        var ended = workItem.HearRunEnded(
            new RunEnded(retry, workItem.WorkspaceId, workItem.Id, PhaseName.Triage, RunState.Finished, null, null, null, "full", null, RetryOf: refused),
            TheDefaultFlow, Now);

        Assert.Equal([new FlowStep.StopAwaiting(refused)], steps);
        Assert.Equal([new EnterPhase(PhaseName.Spec), new StartRunOf(PhaseName.Spec, UnderWay(workItem)!.Value, Lead)], ended);
        Assert.Equal(refused, workItem.Runs.Single(r => r.RunId == retry).RetryOf);
    }

    [Fact]
    public void A_Retry_of_a_Run_the_Work_Item_doesnt_wait_on_moves_nothing()
    {
        var workItem = StartedOnTheFullTrack();
        var specRun = UnderWay(workItem)!.Value;

        var steps = workItem.HearRetriedByAUser(
            new RunRetriedByAUser(Guid.NewGuid(), Guid.NewGuid(), workItem.WorkspaceId, workItem.Id, PhaseName.Spec, Ada, Now), Now);

        Assert.Empty(steps);
        Assert.Equal((WorkItemState.Running, specRun), (workItem.State, UnderWay(workItem)!.Value));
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

    [Fact]
    public void Implement_is_reported_then_waits_for_its_pull_request_and_its_merge_finishes_the_Work_Item()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "small"), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "planned"), TheDefaultFlow, Now);
        var implementRun = UnderWay(workItem)!.Value;

        var implemented = workItem.HearRunEnded(Finishing(workItem, "implemented"), TheDefaultFlow, Now);
        var opened = workItem.Merge.HearPullRequest(OpenPullRequest, Now);
        var merged = workItem.Merge.HearPullRequest(OpenPullRequest with { State = PullRequestState.Merged }, Now.AddHours(1));

        Assert.Equal([new ReportPhase(PhaseName.Implement, implementRun)], implemented);
        Assert.Empty(opened);
        Assert.Equal([new ReachMainBranch(), new ReportMerged(OpenPullRequest with { State = PullRequestState.Merged })], merged);
        Assert.Equal((WorkItemState.Done, Now.AddHours(1)), (workItem.State, workItem.DoneAt));
        Assert.Empty(workItem.Merge.HearPullRequest(OpenPullRequest with { State = PullRequestState.ClosedUnmerged }, Now));
    }

    [Fact]
    public void A_pull_request_merged_into_a_branch_other_than_the_default_leaves_the_Work_Item_waiting_for_one_into_it()
    {
        var workItem = ImplementedOnTheSmallTrack();

        var mergedElsewhere = workItem.Merge.HearPullRequest(OpenPullRequest with { State = PullRequestState.Merged, IntoDefaultBranch = false }, Now);
        var stateAfterwards = workItem.State;
        var mergedIntoTheDefault = workItem.Merge.HearPullRequest(OpenPullRequest with { Number = 8, State = PullRequestState.Merged }, Now);

        Assert.Empty(mergedElsewhere);
        Assert.Equal(WorkItemState.AwaitsPullRequest, stateAfterwards);
        Assert.Contains(new ReachMainBranch(), mergedIntoTheDefault);
        Assert.Equal(WorkItemState.Done, workItem.State);
    }

    [Fact]
    public void A_pull_request_merged_elsewhere_while_Implement_still_runs_leaves_the_Work_Item_waiting_once_it_ends()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "small"), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "planned"), TheDefaultFlow, Now);

        workItem.Merge.HearPullRequest(OpenPullRequest with { State = PullRequestState.Merged, IntoDefaultBranch = false }, Now);
        var implemented = workItem.HearRunEnded(Finishing(workItem, "implemented"), TheDefaultFlow, Now);

        Assert.DoesNotContain(new ReachMainBranch(), implemented);
        Assert.Equal(WorkItemState.AwaitsPullRequest, workItem.State);
    }

    [Fact]
    public void A_pull_request_merged_while_Implement_still_runs_finishes_the_Work_Item_once_it_ends()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "small"), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "planned"), TheDefaultFlow, Now);

        var whileRunning = workItem.Merge.HearPullRequest(OpenPullRequest with { State = PullRequestState.Merged }, Now);
        var implemented = workItem.HearRunEnded(Finishing(workItem, "implemented"), TheDefaultFlow, Now);

        Assert.Empty(whileRunning);
        Assert.Contains(new ReachMainBranch(), implemented);
        Assert.Equal(WorkItemState.Done, workItem.State);
    }

    [Fact]
    public void A_pull_request_that_conflicts_sends_the_Work_Item_to_its_delegating_Users_Inbox()
    {
        var workItem = ImplementedOnTheSmallTrack();
        workItem.Merge.HearPullRequest(OpenPullRequest, Now);

        var conflicting = workItem.Merge.HearWhetherItMerges(OpenPullRequest, merges: false, Now);

        var waiting = Assert.IsType<AwaitUser>(Assert.Single(conflicting));
        Assert.Equal((WaitKind.PullRequestConflicting, OpenPullRequest.Url), (waiting.Kind, waiting.Url));
        Assert.Contains("conflicts with the main branch", waiting.Why);
        Assert.Equal(WorkItemState.AwaitsUser, workItem.State);
        Assert.Empty(workItem.Merge.HearWhetherItMerges(OpenPullRequest, merges: false, Now));
    }

    [Fact]
    public void Resolve_starts_a_Run_of_Implement_told_which_pull_request_to_resolve_and_its_end_waits_for_the_pull_request_again()
    {
        var workItem = ImplementedOnTheSmallTrack();
        workItem.Merge.HearPullRequest(OpenPullRequest, Now);
        workItem.Merge.HearWhetherItMerges(OpenPullRequest, merges: false, Now);
        var waitId = workItem.Waiting!.WaitId;

        var resolving = workItem.Merge.Resolve(Ada, TheDefaultFlow, Now);
        var runId = UnderWay(workItem)!.Value;
        var resolved = workItem.HearRunEnded(Finishing(workItem, "implemented"), TheDefaultFlow, Now);

        Assert.Null(resolving.Refusal);
        Assert.Equal([new FlowStep.StopAwaiting(waitId), new StartRunOf(PhaseName.Implement, runId, Builder, ResolvingConflictOf: OpenPullRequest.Url)], resolving.Steps);
        Assert.Equal([new ReportPhase(PhaseName.Implement, runId)], resolved);
        Assert.Equal(WorkItemState.AwaitsPullRequest, workItem.State);
    }

    [Fact]
    public void Resolve_is_refused_when_no_pull_request_of_the_Work_Item_conflicts()
    {
        var workItem = ImplementedOnTheSmallTrack();

        Assert.Equal("DEMO-1's pull request has no conflict to resolve.", workItem.Merge.Resolve(Ada, TheDefaultFlow, Now).Refusal);
    }

    [Fact]
    public void A_conflict_fixed_on_GitHub_before_a_User_resolves_it_takes_the_Work_Item_back_to_waiting_for_its_pull_request()
    {
        var workItem = ImplementedOnTheSmallTrack();
        workItem.Merge.HearWhetherItMerges(OpenPullRequest, merges: false, Now);
        var waitId = workItem.Waiting!.WaitId;

        var mergesAgain = workItem.Merge.HearWhetherItMerges(OpenPullRequest, merges: true, Now);

        Assert.Equal([new FlowStep.StopAwaiting(waitId)], mergesAgain);
        Assert.Equal(WorkItemState.AwaitsPullRequest, workItem.State);
    }

    [Fact]
    public void A_conflicting_pull_request_merged_all_the_same_finishes_the_Work_Item()
    {
        var workItem = ImplementedOnTheSmallTrack();
        workItem.Merge.HearWhetherItMerges(OpenPullRequest, merges: false, Now);

        var merged = workItem.Merge.HearPullRequest(OpenPullRequest with { State = PullRequestState.Merged }, Now);

        Assert.Contains(new ReachMainBranch(), merged);
        Assert.Equal((WorkItemState.Done, null), (workItem.State, workItem.Waiting));
    }

    [Fact]
    public void A_pull_request_closed_unmerged_sends_the_Work_Item_to_its_delegating_Users_Inbox_and_reopening_it_takes_it_back()
    {
        var workItem = ImplementedOnTheSmallTrack();

        var closed = workItem.Merge.HearPullRequest(OpenPullRequest with { State = PullRequestState.ClosedUnmerged }, Now);
        var waitId = workItem.Waiting!.WaitId;
        var reopened = workItem.Merge.HearPullRequest(OpenPullRequest, Now);

        var waiting = Assert.IsType<AwaitUser>(Assert.Single(closed));
        Assert.Equal((WaitKind.PullRequestClosedUnmerged, OpenPullRequest.Url), (waiting.Kind, waiting.Url));
        Assert.Equal([new FlowStep.StopAwaiting(waitId)], reopened);
        Assert.Equal(WorkItemState.AwaitsPullRequest, workItem.State);
    }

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

    private static WorkItem Synthesised(FlowOfAProject flow)
    {
        var workItem = StartedOnTheFullTrack();
        workItem.HearRunEnded(Finishing(workItem, "specified"), flow, Now);
        workItem.Approve(PhaseName.Spec, Ada, Now, flow);
        foreach (var planner in workItem.RunsUnderWay.ToList())
        {
            workItem.HearRunEnded(Finishing(workItem, planner.RunId, "planned"), flow, Now);
        }

        workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem)!.Value, "planned"), flow, Now);
        return workItem;
    }

    private static IReadOnlyList<FlowStep> Commenting(WorkItem workItem, FlowOfAProject flow, params string[] outcomes)
    {
        var steps = new List<FlowStep>();
        foreach (var (comment, outcome) in workItem.RunsUnderWay.ToList().Zip(outcomes))
        {
            steps.AddRange(workItem.HearRunEnded(Finishing(workItem, comment.RunId, outcome), flow, Now));
        }

        return steps;
    }

    private static FlowOfAProject DiscussingFor(int rounds) => new(
    [
        .. TheDefaultFlow.Phases.Where(p => p.Name != PhaseName.Plan),
        TheDefaultFlow.PhaseOf(PhaseName.Plan) with { DiscussionRounds = rounds },
    ]);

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
