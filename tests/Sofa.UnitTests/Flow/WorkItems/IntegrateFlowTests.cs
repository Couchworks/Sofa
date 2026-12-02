using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class IntegrateFlowTests
{
    private const string IntegrationBranch = "sofa/WEB-13";
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Ada = Guid.NewGuid();
    private static readonly Guid Triager = Guid.NewGuid();
    private static readonly Guid Lead = Guid.NewGuid();
    private static readonly Guid Builder = Guid.NewGuid();
    private static readonly Guid CorrectnessReviewer = Guid.NewGuid();
    private static readonly Guid StandardsReviewer = Guid.NewGuid();
    private static readonly Guid Integrator = Guid.NewGuid();

    private static readonly FlowOfAProject Flow = new(
    [
        new PhaseInFlow(PhaseName.Triage, 0, Gate.Auto, Triager),
        new PhaseInFlow(PhaseName.Spec, 1, Gate.Approve, Lead),
        new PhaseInFlow(PhaseName.Plan, 2, Gate.Approve, Lead),
        new PhaseInFlow(PhaseName.Implement, 3, Gate.Auto, Builder),
        new PhaseInFlow(PhaseName.Review, 4, Gate.Auto, Lead, Pattern.ReviewAndTriage, [CorrectnessReviewer, StandardsReviewer]),
        new PhaseInFlow(PhaseName.Integrate, 5, Gate.Auto, Integrator),
    ]);

    private static readonly PlannedChild SettingsPage = new("Settings page", "The page and its route.", ["A settings page opens from the header."]);
    private static readonly PlannedChild ThemeSwitch = new("Theme switch", "The switch between light and dark.", ["The theme switches at once."]);

    private static WorkItem Opened() => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        Number = 13,
        Key = "WEB-13",
        Title = "Add a settings page",
        RequestId = Guid.NewGuid(),
        RequestRepository = "acme/web",
        RequestNumber = 40,
        RequestUrl = "https://github.com/acme/web/issues/40",
        DelegatingUserId = Ada,
        OpenedAt = Now,
    };

    private static Guid UnderWay(WorkItem workItem) => workItem.RunsUnderWay.First().RunId;

    private static RunEnded Finishing(WorkItem workItem, string outcome, IReadOnlyList<PlannedChild>? children = null) =>
        new(UnderWay(workItem), workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, RunState.Finished, null, null, null, outcome, null,
            Children: children);

    private static (WorkItem Root, List<WorkItem> Children) Split()
    {
        var root = Opened();
        root.Begin(Flow, Now);
        root.HearRunEnded(Finishing(root, "full"), Flow, Now);
        root.HearRunEnded(Finishing(root, "specified"), Flow, Now);
        root.Approve(PhaseName.Spec, Ada, Now, Flow);
        root.HearRunEnded(Finishing(root, "planned", [SettingsPage, ThemeSwitch]), Flow, Now);
        root.Approve(PhaseName.Plan, Ada, Now, Flow);
        return (root, [.. root.Split.Children(firstNumber: 14, Now)]);
    }

    private static WorkItemPullRequest PullRequestOf(WorkItem child, PullRequestState state = PullRequestState.Open) =>
        new("acme/web", 100 + child.Number, $"https://github.com/acme/web/pull/{100 + child.Number}", state, IntoDefaultBranch: false, IntegrationBranch);

    private static readonly WorkItemPullRequest RootsPullRequest =
        new("acme/web", 200, "https://github.com/acme/web/pull/200", PullRequestState.Open, IntoDefaultBranch: true, "main");

    private static void Reviewed(WorkItem child)
    {
        child.HearRunEnded(Finishing(child, "implemented"), Flow, Now);
        foreach (var reviewer in child.RunsUnderWay.ToList())
        {
            child.HearRunEnded(new RunEnded(reviewer.RunId, child.WorkspaceId, child.Id, PhaseName.Review, RunState.Finished, null,
                null, null, "reviewed", null), Flow, Now);
        }
    }

    private static WorkItem Queued()
    {
        var (_, children) = Split();
        var child = children[0];
        child.Begin(Flow, Now);
        child.Merge.HearPullRequest(PullRequestOf(child), Now);
        Reviewed(child);
        return child;
    }

    private static WorkItem RootAwaitingItsPullRequest()
    {
        var (root, _) = Split();
        root.Split.HearChildrenDone(2, 2, Flow, Now);
        root.Merge.HearPullRequest(RootsPullRequest, Now);
        return root;
    }

    [Fact]
    public void A_queued_child_whose_pull_request_conflicts_with_its_Integration_branch_starts_a_Run_of_the_Integrator_without_a_User()
    {
        var child = Queued();

        var conflicting = child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, Flow);

        Assert.Equal([new EnterPhase(PhaseName.Integrate), new StartRunOf(PhaseName.Integrate, UnderWay(child), Integrator)], conflicting);
        Assert.Equal((WorkItemState.Running, PhaseName.Integrate), (child.State, child.Phase));
        Assert.Null(child.Waiting);
    }

    [Fact]
    public void A_queued_child_refused_a_merge_by_GitHub_conflicting_also_starts_a_Run_of_the_Integrator()
    {
        var child = Queued();

        var refusing = child.Merge.HearMergeRefused(MergeRefusal.Conflicting, "It no longer merges into sofa/WEB-13.", Flow, Now);

        Assert.Contains(new StartRunOf(PhaseName.Integrate, UnderWay(child), Integrator), refusing);
        Assert.Equal((WorkItemState.Running, PhaseName.Integrate), (child.State, child.Phase));
    }

    [Fact]
    public void A_child_awaiting_its_pull_request_after_its_Review_whose_pull_request_conflicts_starts_the_Integrator_too()
    {
        var (_, children) = Split();
        var child = children[0];
        child.Begin(Flow, Now);
        Reviewed(child);

        child.Merge.HearPullRequest(PullRequestOf(child), Now);
        var conflicting = child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, Flow);

        Assert.Contains(conflicting, step => step is StartRunOf { Phase: PhaseName.Integrate });
    }

    [Fact]
    public void A_child_still_being_built_or_reviewed_hears_its_conflict_only_once_it_is_queued()
    {
        var (_, children) = Split();
        var child = children[0];
        child.Begin(Flow, Now);
        child.Merge.HearPullRequest(PullRequestOf(child), Now);

        Assert.Empty(child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, Flow));
        Assert.Equal((WorkItemState.Running, PhaseName.Implement), (child.State, child.Phase));
    }

    [Fact]
    public void An_Integrator_that_finishes_queues_its_child_again_without_a_new_Review()
    {
        var child = Queued();
        child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, Flow);
        var reviewRuns = child.Runs.Count(r => r.Phase == PhaseName.Review);

        var integrated = child.HearRunEnded(Finishing(child, "integrated"), Flow, Now);

        Assert.Equal([new QueueToMerge(PullRequestOf(child))], integrated);
        Assert.Equal((WorkItemState.QueuedToMerge, PhaseName.Integrate), (child.State, child.Phase));
        Assert.Equal(reviewRuns, child.Runs.Count(r => r.Phase == PhaseName.Review));
        Assert.Equal(PhaseOutcomes.Integrated.Name, child.PhaseEnds.Last().Outcome);
    }

    [Fact]
    public void A_child_queued_again_by_its_Integrator_is_done_once_Sofa_merges_it()
    {
        var child = Queued();
        child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, Flow);
        child.HearRunEnded(Finishing(child, "integrated"), Flow, Now);

        var merging = child.Merge.HearPullRequest(PullRequestOf(child, PullRequestState.Merged), Now);

        Assert.Equal([new ChildDone()], merging);
        Assert.Equal(WorkItemState.Done, child.State);
    }

    [Fact]
    public void A_child_whose_head_moved_after_its_Integrator_pushed_goes_back_to_Review()
    {
        var child = Queued();
        child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, Flow);
        child.HearRunEnded(Finishing(child, "integrated"), Flow, Now);

        var refusing = child.Merge.HearMergeRefused(MergeRefusal.HeadMoved, "Its head moved.", Flow, Now);

        Assert.Contains(new EnterPhase(PhaseName.Review), refusing);
    }

    [Fact]
    public void An_Integrator_Run_gone_wrong_past_its_retries_waits_for_the_delegating_User()
    {
        var child = Queued();
        child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, Flow);

        var failing = child.HearRunEnded(new RunEnded(UnderWay(child), child.WorkspaceId, child.Id, PhaseName.Integrate, RunState.Failed,
            "Claude Code exited 1.", null, null, null, null), Flow, Now);

        Assert.Contains(failing, step => step is AwaitUser { Kind: WaitKind.RunGoneWrong });
        Assert.Equal((WorkItemState.AwaitsUser, PhaseName.Integrate), (child.State, child.Phase));
    }

    [Fact]
    public void An_Integrator_asking_a_Question_waits_for_the_answer_and_its_next_Run_integrates_again()
    {
        var child = Queued();
        child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now, Flow);
        var questionId = Guid.NewGuid();

        child.HearRunEnded(new RunEnded(UnderWay(child), child.WorkspaceId, child.Id, PhaseName.Integrate, RunState.Finished, null, null, null, null,
            new AskedQuestion(questionId, "Keep both colour sets?")), Flow, Now);
        var answered = child.HearQuestionAnswered(questionId, Flow, Now);

        Assert.Contains(answered, step => step is StartRunOf { Phase: PhaseName.Integrate });
        Assert.Equal(WorkItemState.Running, child.State);
    }

    [Fact]
    public void A_child_still_conflicting_after_its_Integrator_resolved_it_three_times_in_a_row_waits_for_a_Users_Resolve()
    {
        var child = Queued();
        for (var integration = 0; integration < WorkItemMerge.MostIntegrationsInARow; integration++)
        {
            child.Merge.HearMergeRefused(MergeRefusal.Conflicting, "It no longer merges.", Flow, Now);
            child.HearRunEnded(Finishing(child, "integrated"), Flow, Now);
        }

        var conflictingAgain = child.Merge.HearMergeRefused(MergeRefusal.Conflicting, "It no longer merges.", Flow, Now);

        Assert.DoesNotContain(conflictingAgain, step => step is StartRunOf);
        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.PullRequestConflicting), (child.State, child.WaitingFor));
        Assert.Contains("its Integrator resolved it 3 times in a row", child.WaitingBecause);
    }

    [Fact]
    public void A_child_reviewed_again_gets_its_Integrator_again_after_conflicting_three_times_before()
    {
        var child = Queued();
        for (var integration = 0; integration < WorkItemMerge.MostIntegrationsInARow; integration++)
        {
            child.Merge.HearMergeRefused(MergeRefusal.Conflicting, "It no longer merges.", Flow, Now);
            child.HearRunEnded(Finishing(child, "integrated"), Flow, Now);
        }

        child.Merge.HearMergeRefused(MergeRefusal.HeadMoved, "Its head moved.", Flow, Now);
        foreach (var reviewer in child.RunsUnderWay.ToList())
        {
            child.HearRunEnded(new RunEnded(reviewer.RunId, child.WorkspaceId, child.Id, PhaseName.Review, RunState.Finished, null,
                null, null, "reviewed", null), Flow, Now);
        }

        var conflicting = child.Merge.HearMergeRefused(MergeRefusal.Conflicting, "It no longer merges.", Flow, Now);

        Assert.Contains(conflicting, step => step is StartRunOf { Phase: PhaseName.Integrate });
    }

    [Fact]
    public void Once_every_child_is_done_the_root_enters_Integrate_and_opens_its_pull_request()
    {
        var (root, _) = Split();

        var withNoneLeft = root.Split.HearChildrenDone(2, 2, Flow, Now);

        Assert.Equal([new EnterPhase(PhaseName.Integrate), new OpenRootPullRequest()], withNoneLeft);
        Assert.Equal((WorkItemState.AwaitsPullRequest, PhaseName.Integrate), (root.State, root.Phase));
        Assert.Empty(root.RunsUnderWay);
    }

    [Fact]
    public void The_roots_pull_request_conflicting_with_the_main_branch_starts_a_Run_of_the_Integrator_on_the_root()
    {
        var root = RootAwaitingItsPullRequest();

        var conflicting = root.Merge.HearWhetherItMerges(RootsPullRequest, merges: false, Now, Flow);

        Assert.Equal([new EnterPhase(PhaseName.Integrate), new StartRunOf(PhaseName.Integrate, UnderWay(root), Integrator)], conflicting);
        Assert.Null(root.Waiting);
    }

    [Fact]
    public void Once_the_roots_Integrator_finishes_the_root_awaits_its_pull_request_again_and_its_merge_finishes_it()
    {
        var root = RootAwaitingItsPullRequest();
        root.Merge.HearWhetherItMerges(RootsPullRequest, merges: false, Now, Flow);

        var integrated = root.HearRunEnded(Finishing(root, "integrated"), Flow, Now);
        var mergeable = root.Merge.HearWhetherItMerges(RootsPullRequest, merges: true, Now, Flow);
        var merging = root.Merge.HearPullRequest(RootsPullRequest with { State = PullRequestState.Merged }, Now);

        Assert.Empty(integrated);
        Assert.Empty(mergeable);
        Assert.Equal(WorkItemState.Done, root.State);
        Assert.Contains(new ReachMainBranch(), merging);
    }

    [Fact]
    public void An_unsplit_Work_Items_conflict_still_waits_for_a_Users_Resolve()
    {
        var workItem = Opened();
        workItem.Begin(Flow, Now);
        workItem.HearRunEnded(Finishing(workItem, "small"), Flow, Now);
        workItem.HearRunEnded(Finishing(workItem, "planned"), Flow, Now);
        var pullRequest = new WorkItemPullRequest("acme/web", 150, "https://github.com/acme/web/pull/150", PullRequestState.Open, true, "main");
        workItem.Merge.HearPullRequest(pullRequest, Now);
        Reviewed(workItem);

        var conflicting = workItem.Merge.HearWhetherItMerges(pullRequest, merges: false, Now, Flow);

        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.PullRequestConflicting), (workItem.State, workItem.WaitingFor));
        Assert.DoesNotContain(conflicting, step => step is StartRunOf);
    }

    [Fact]
    public void Integrate_is_never_entered_by_the_Flows_order_so_an_unsplit_Work_Item_reviewed_awaits_its_pull_request()
    {
        var workItem = Opened();
        workItem.Begin(Flow, Now);
        workItem.HearRunEnded(Finishing(workItem, "small"), Flow, Now);
        workItem.HearRunEnded(Finishing(workItem, "planned"), Flow, Now);
        Reviewed(workItem);

        Assert.Equal((WorkItemState.AwaitsPullRequest, PhaseName.Review), (workItem.State, workItem.Phase));
        Assert.Null(Flow.After(PhaseName.Review, Track.Full));
    }

    [Fact]
    public void A_Flow_without_Integrate_leaves_a_conflicting_child_and_a_split_root_to_a_User_as_before()
    {
        var withoutIntegrate = new FlowOfAProject([.. Flow.Phases.Where(p => p.Name != PhaseName.Integrate)]);
        var child = Queued();
        var root = RootAwaitingItsPullRequest();

        child.Merge.HearMergeRefused(MergeRefusal.Conflicting, "It no longer merges.", withoutIntegrate, Now);
        root.Merge.HearWhetherItMerges(RootsPullRequest, merges: false, Now, withoutIntegrate);

        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.PullRequestConflicting), (child.State, child.WaitingFor));
        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.PullRequestConflicting), (root.State, root.WaitingFor));
    }
}
