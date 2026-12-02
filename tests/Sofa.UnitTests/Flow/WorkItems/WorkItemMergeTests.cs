using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;
using static Sofa.UnitTests.Flow.WorkItems.TestWorkItems;

namespace Sofa.UnitTests.Flow.WorkItems;

public class WorkItemMergeTests
{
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
}
