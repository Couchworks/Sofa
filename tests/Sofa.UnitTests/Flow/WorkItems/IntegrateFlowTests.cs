using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class IntegrateFlowTests : TestWorkItems
{
    private static (WorkItem Root, List<WorkItem> Children) Split() => TestWorkItems.Split(WithAnIntegrate, SettingsPage, ThemeSwitch);

    private static WorkItem Queued() => TestWorkItems.Queued(WithAnIntegrate);

    private static void Reviewed(WorkItem child) => TestWorkItems.Reviewed(child, WithAnIntegrate);

    private static WorkItem IntegratedAsOftenAsInARow()
    {
        var child = Queued();
        for (var integration = 0; integration < WorkItemMerge.MostIntegrationsInARow; integration++)
        {
            child.Merge.HearMergeRefused(MergeRefusal.Conflicting, "It no longer merges.", WithAnIntegrate, Now);
            child.HearRunEnded(Finishing(child, "integrated"), WithAnIntegrate, Now);
        }

        return child;
    }

    private static readonly WorkItemPullRequest RootsPullRequest =
        new("acme/web", 200, "https://github.com/acme/web/pull/200", PullRequestState.Open, IntoDefaultBranch: true, "main");

    private static WorkItem RootAwaitingItsPullRequest()
    {
        var (root, _) = Split();
        root.Split.HearChildrenDone(2, 2, WithAnIntegrate, Now);
        root.Merge.HearPullRequest(RootsPullRequest, Now);
        return root;
    }

    [Fact]
    public void A_queued_child_whose_pull_request_conflicts_with_its_Integration_branch_starts_a_Run_of_the_Integrator_without_a_User()
    {
        var child = Queued();

        var conflicting = child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, WithAnIntegrate);

        Assert.Equal([new EnterPhase(PhaseName.Integrate), new StartRunOf(PhaseName.Integrate, UnderWay(child), Integrator)], conflicting);
        Assert.Equal((WorkItemState.Running, PhaseName.Integrate), (child.State, child.Phase));
        Assert.Null(child.Waiting);
    }

    [Fact]
    public void An_unsplit_roots_pull_request_that_conflicts_with_the_main_branch_starts_a_Run_of_the_Integrator_and_then_awaits_its_merge_again()
    {
        var root = InImplementOnTheSmallTrack(Opened(Ada), WithAnIntegrate);
        Reviewed(root);
        root.Merge.HearPullRequest(OpenPullRequest, Now);

        var conflicting = root.Merge.HearWhetherItMerges(OpenPullRequest, merges: false, Now, WithAnIntegrate);
        var integratorRun = UnderWay(root);
        var integrated = root.HearRunEnded(Finishing(root, "integrated"), WithAnIntegrate, Now);

        Assert.Equal([new EnterPhase(PhaseName.Integrate), new StartRunOf(PhaseName.Integrate, integratorRun, Integrator)], conflicting);
        Assert.Empty(integrated);
        Assert.Equal((WorkItemState.AwaitsPullRequest, (WaitDetails?)null), (root.State, root.Waiting));
    }

    [Fact]
    public void A_queued_child_refused_a_merge_by_GitHub_conflicting_also_starts_a_Run_of_the_Integrator()
    {
        var child = Queued();

        var refusing = child.Merge.HearMergeRefused(MergeRefusal.Conflicting, "It no longer merges into sofa/WEB-13.", WithAnIntegrate, Now);

        Assert.Contains(new StartRunOf(PhaseName.Integrate, UnderWay(child), Integrator), refusing);
        Assert.Equal((WorkItemState.Running, PhaseName.Integrate), (child.State, child.Phase));
    }

    [Fact]
    public void A_child_awaiting_its_pull_request_after_its_Review_whose_pull_request_conflicts_starts_the_Integrator_too()
    {
        var (_, children) = Split();
        var child = children[0];
        child.Begin(WithAnIntegrate, Now);
        Reviewed(child);

        child.Merge.HearPullRequest(PullRequestOf(child), Now);
        var conflicting = child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, WithAnIntegrate);

        Assert.Contains(conflicting, step => step is StartRunOf { Phase: PhaseName.Integrate });
    }

    [Fact]
    public void A_child_still_being_built_or_reviewed_hears_its_conflict_only_once_it_is_queued()
    {
        var (_, children) = Split();
        var child = children[0];
        child.Begin(WithAnIntegrate, Now);
        child.Merge.HearPullRequest(PullRequestOf(child), Now);

        Assert.Empty(child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, WithAnIntegrate));
        Assert.Equal((WorkItemState.Running, PhaseName.Implement), (child.State, child.Phase));
    }

    [Fact]
    public void An_Integrator_that_finishes_queues_its_child_again_without_a_new_Review()
    {
        var child = Queued();
        child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, WithAnIntegrate);
        var reviewRuns = child.Runs.Count(r => r.Phase == PhaseName.Review);

        var integrated = child.HearRunEnded(Finishing(child, "integrated"), WithAnIntegrate, Now);

        Assert.Equal([new QueueToMerge(PullRequestOf(child))], integrated);
        Assert.Equal((WorkItemState.QueuedToMerge, PhaseName.Integrate), (child.State, child.Phase));
        Assert.Equal(reviewRuns, child.Runs.Count(r => r.Phase == PhaseName.Review));
        Assert.Equal(PhaseOutcomes.Integrated.Name, child.PhaseEnds.Last().Outcome);
    }

    [Fact]
    public void A_child_queued_again_by_its_Integrator_is_done_once_Sofa_merges_it()
    {
        var child = Queued();
        child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, WithAnIntegrate);
        child.HearRunEnded(Finishing(child, "integrated"), WithAnIntegrate, Now);

        var merging = child.Merge.HearPullRequest(PullRequestOf(child, PullRequestState.Merged), Now);

        Assert.Equal([new ChildDone()], merging);
        Assert.Equal(WorkItemState.Done, child.State);
    }

    [Fact]
    public void A_child_whose_head_moved_after_its_Integrator_pushed_goes_back_to_Review()
    {
        var child = Queued();
        child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, WithAnIntegrate);
        child.HearRunEnded(Finishing(child, "integrated"), WithAnIntegrate, Now);

        var refusing = child.Merge.HearMergeRefused(MergeRefusal.HeadMoved, "Its head moved.", WithAnIntegrate, Now);

        Assert.Contains(new EnterPhase(PhaseName.Review), refusing);
    }

    [Fact]
    public void An_Integrator_Run_gone_wrong_past_its_retries_waits_for_the_delegating_User()
    {
        var child = Queued();
        child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, WithAnIntegrate);

        var failing = child.HearRunEnded(new RunEnded(UnderWay(child), child.WorkspaceId, child.Id, PhaseName.Integrate, RunState.Failed,
            "Claude Code exited 1.", null, null, null, null), WithAnIntegrate, Now);

        Assert.Contains(failing, step => step is AwaitUser { Kind: WaitKind.RunGoneWrong });
        Assert.Equal((WorkItemState.AwaitsUser, PhaseName.Integrate), (child.State, child.Phase));
    }

    [Fact]
    public void An_Integrator_asking_a_Question_waits_for_the_answer_and_its_next_Run_integrates_again()
    {
        var child = Queued();
        child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, WithAnIntegrate);
        var questionId = Guid.NewGuid();

        child.HearRunEnded(new RunEnded(UnderWay(child), child.WorkspaceId, child.Id, PhaseName.Integrate, RunState.Finished, null, null, null, null,
            new AskedQuestion(questionId, "Keep both colour sets?")), WithAnIntegrate, Now);
        var answered = child.HearQuestionAnswered(questionId, WithAnIntegrate, Now);

        Assert.Contains(answered, step => step is StartRunOf { Phase: PhaseName.Integrate });
        Assert.Equal(WorkItemState.Running, child.State);
    }

    [Fact]
    public void A_child_still_conflicting_after_its_Integrator_resolved_it_three_times_in_a_row_waits_for_a_Users_Resolve()
    {
        var child = IntegratedAsOftenAsInARow();

        var conflictingAgain = child.Merge.HearMergeRefused(MergeRefusal.Conflicting, "It no longer merges.", WithAnIntegrate, Now);

        Assert.DoesNotContain(conflictingAgain, step => step is StartRunOf);
        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.PullRequestConflicting), (child.State, child.WaitingFor));
        Assert.Contains("its Integrator resolved it 3 times in a row", child.WaitingBecause);
    }

    [Fact]
    public void A_child_reviewed_again_gets_its_Integrator_again_after_conflicting_three_times_before()
    {
        var child = IntegratedAsOftenAsInARow();

        child.Merge.HearMergeRefused(MergeRefusal.HeadMoved, "Its head moved.", WithAnIntegrate, Now);
        foreach (var reviewer in child.RunsUnderWay.ToList())
        {
            child.HearRunEnded(new RunEnded(reviewer.RunId, child.WorkspaceId, child.Id, PhaseName.Review, RunState.Finished, null,
                null, null, "reviewed", null), WithAnIntegrate, Now);
        }

        var conflicting = child.Merge.HearMergeRefused(MergeRefusal.Conflicting, "It no longer merges.", WithAnIntegrate, Now);

        Assert.Contains(conflicting, step => step is StartRunOf { Phase: PhaseName.Integrate });
    }

    [Fact]
    public void Once_every_child_is_done_the_root_enters_Integrate_and_opens_its_pull_request()
    {
        var (root, _) = Split();

        var withNoneLeft = root.Split.HearChildrenDone(2, 2, WithAnIntegrate, Now);

        Assert.Equal([new EnterPhase(PhaseName.Integrate), new OpenRootPullRequest()], withNoneLeft);
        Assert.Equal((WorkItemState.AwaitsPullRequest, PhaseName.Integrate), (root.State, root.Phase));
        Assert.Empty(root.RunsUnderWay);
    }

    [Fact]
    public void The_roots_pull_request_conflicting_with_the_main_branch_starts_a_Run_of_the_Integrator_on_the_root()
    {
        var root = RootAwaitingItsPullRequest();

        var conflicting = root.Merge.HearWhetherItMerges(RootsPullRequest, merges: false, Now, WithAnIntegrate);

        Assert.Equal([new EnterPhase(PhaseName.Integrate), new StartRunOf(PhaseName.Integrate, UnderWay(root), Integrator)], conflicting);
        Assert.Null(root.Waiting);
    }

    [Fact]
    public void Once_the_roots_Integrator_finishes_the_root_awaits_its_pull_request_again_and_its_merge_finishes_it()
    {
        var root = RootAwaitingItsPullRequest();
        root.Merge.HearWhetherItMerges(RootsPullRequest, merges: false, Now, WithAnIntegrate);

        var integrated = root.HearRunEnded(Finishing(root, "integrated"), WithAnIntegrate, Now);
        var mergeable = root.Merge.HearWhetherItMerges(RootsPullRequest, merges: true, Now, WithAnIntegrate);
        var merging = root.Merge.HearPullRequest(RootsPullRequest with { State = PullRequestState.Merged }, Now);

        Assert.Empty(integrated);
        Assert.Empty(mergeable);
        Assert.Equal(WorkItemState.Done, root.State);
        Assert.Contains(new ReachMainBranch(), merging);
    }

    [Fact]
    public void Integrate_is_never_entered_by_the_Flows_order_so_an_unsplit_Work_Item_reviewed_awaits_its_pull_request()
    {
        var workItem = InImplementOnTheSmallTrack(OpenedInWeb(), WithAnIntegrate);
        Reviewed(workItem);

        Assert.Equal((WorkItemState.AwaitsPullRequest, PhaseName.Review), (workItem.State, workItem.Phase));
        Assert.Null(WithAnIntegrate.After(PhaseName.Review, Track.Full));
    }

    [Fact]
    public void A_Flow_without_Integrate_leaves_a_conflicting_child_and_a_split_root_to_a_User_as_before()
    {
        var withoutIntegrate = new FlowOfAProject([.. WithAnIntegrate.Phases.Where(p => p.Name != PhaseName.Integrate)]);
        var child = Queued();
        var root = RootAwaitingItsPullRequest();

        child.Merge.HearMergeRefused(MergeRefusal.Conflicting, "It no longer merges.", withoutIntegrate, Now);
        root.Merge.HearWhetherItMerges(RootsPullRequest, merges: false, Now, withoutIntegrate);

        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.PullRequestConflicting), (child.State, child.WaitingFor));
        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.PullRequestConflicting), (root.State, root.WaitingFor));
    }
}
