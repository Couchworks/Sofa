using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class IntegrationFlowTests
{
    private const string IntegrationBranch = "sofa/WEB-13";
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Ada = Guid.NewGuid();
    private static readonly Guid Triager = Guid.NewGuid();
    private static readonly Guid Lead = Guid.NewGuid();
    private static readonly Guid Builder = Guid.NewGuid();
    private static readonly Guid CorrectnessReviewer = Guid.NewGuid();
    private static readonly Guid StandardsReviewer = Guid.NewGuid();

    private static readonly FlowOfAProject Flow = new(
    [
        new PhaseInFlow(PhaseName.Triage, 0, Gate.Auto, Triager),
        new PhaseInFlow(PhaseName.Spec, 1, Gate.Approve, Lead),
        new PhaseInFlow(PhaseName.Plan, 2, Gate.Approve, Lead),
        new PhaseInFlow(PhaseName.Implement, 3, Gate.Auto, Builder),
        new PhaseInFlow(PhaseName.Review, 4, Gate.Auto, Lead, Pattern.ReviewAndTriage, [CorrectnessReviewer, StandardsReviewer]),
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

    private static WorkItemPullRequest PullRequestOf(WorkItem child, PullRequestState state = PullRequestState.Open, string into = IntegrationBranch) =>
        new("acme/web", 100 + child.Number, $"https://github.com/acme/web/pull/{100 + child.Number}", state, IntoDefaultBranch: into == "main", into);

    private static IReadOnlyList<FlowStep> Reviewed(WorkItem child)
    {
        child.HearRunEnded(Finishing(child, "implemented"), Flow, Now);
        var steps = new List<FlowStep>();
        foreach (var reviewer in child.RunsUnderWay.ToList())
        {
            steps.AddRange(child.HearRunEnded(new RunEnded(reviewer.RunId, child.WorkspaceId, child.Id, PhaseName.Review, RunState.Finished, null,
                null, null, "reviewed", null), Flow, Now));
        }

        return steps;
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

    [Fact]
    public void Splitting_names_the_roots_Integration_branch_and_the_children_wait_for_it_before_anything_starts()
    {
        var (root, children) = Split();

        Assert.Equal(IntegrationBranch, root.IntegrationBranch);
        Assert.All(children, c => Assert.Equal((WorkItemState.AwaitsIntegrationBranch, IntegrationBranch), (c.State, c.IntegrationBranch)));
        Assert.All(children, c => Assert.Empty(c.Runs));
    }

    [Fact]
    public void Once_its_Integration_branch_is_made_a_child_starts_Implement_from_it()
    {
        var (_, children) = Split();

        var starting = children[0].Begin(Flow, Now);

        Assert.Equal([new EnterPhase(PhaseName.Implement), new StartRunOf(PhaseName.Implement, UnderWay(children[0]), Builder)], starting);
        Assert.Empty(children[0].Begin(Flow, Now));
    }

    [Fact]
    public void A_child_whose_Review_ends_without_a_fix_is_queued_to_merge_its_pull_request_into_the_Integration_branch()
    {
        var (_, children) = Split();
        var child = children[0];
        child.Begin(Flow, Now);
        child.Merge.HearPullRequest(PullRequestOf(child), Now);

        var reviewing = Reviewed(child);

        Assert.Equal(WorkItemState.QueuedToMerge, child.State);
        Assert.Contains(new QueueToMerge(PullRequestOf(child)), reviewing);
    }

    [Fact]
    public void A_child_reviewed_before_its_pull_request_is_heard_is_queued_once_it_opens()
    {
        var (_, children) = Split();
        var child = children[0];
        child.Begin(Flow, Now);

        var reviewing = Reviewed(child);
        var opening = child.Merge.HearPullRequest(PullRequestOf(child), Now);

        Assert.DoesNotContain(reviewing, step => step is QueueToMerge);
        Assert.Equal([new QueueToMerge(PullRequestOf(child))], opening);
        Assert.Equal(WorkItemState.QueuedToMerge, child.State);
    }

    [Fact]
    public void A_child_whose_pull_request_goes_elsewhere_than_its_Integration_branch_is_never_queued_and_waits_for_a_User()
    {
        var (_, children) = Split();
        var child = children[0];
        child.Begin(Flow, Now);
        child.Merge.HearPullRequest(PullRequestOf(child, into: "main"), Now);

        var reviewing = Reviewed(child);

        Assert.DoesNotContain(reviewing, step => step is QueueToMerge);
        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.MergeRefused), (child.State, child.WaitingFor));
        Assert.Contains("goes into main, not its Integration branch sofa/WEB-13", child.WaitingBecause);
    }

    [Fact]
    public void A_child_merged_into_its_Integration_branch_is_done()
    {
        var child = Queued();

        var merging = child.Merge.HearPullRequest(PullRequestOf(child, PullRequestState.Merged), Now);

        Assert.Equal(WorkItemState.Done, child.State);
        Assert.Equal([new ChildDone()], merging);
    }

    [Fact]
    public void A_queued_child_whose_head_moved_goes_back_to_Review_in_a_new_round()
    {
        var child = Queued();

        var refusing = child.Merge.HearMergeRefused(MergeRefusal.HeadMoved, "Its head moved.", Flow, Now);

        Assert.Equal((WorkItemState.Running, PhaseName.Review), (child.State, child.Phase));
        Assert.Contains(new EnterPhase(PhaseName.Review), refusing);
        Assert.Equal(2, child.RunsUnderWay.Count);
        Assert.All(child.RunsUnderWay, r => Assert.Equal(2, r.Round));
    }

    [Fact]
    public void A_queued_child_whose_pull_request_conflicts_with_its_Integration_branch_waits_for_a_Users_Resolve()
    {
        var child = Queued();

        var conflicting = child.Merge.HearWhetherItMerges(PullRequestOf(child), merges: false, Now);
        var resolving = child.Merge.Resolve(Ada, Flow, Now);

        Assert.Contains(conflicting, step => step is AwaitUser { Kind: WaitKind.PullRequestConflicting });
        Assert.Contains("conflicts with its Integration branch sofa/WEB-13", conflicting.OfType<AwaitUser>().Single().Why);
        Assert.Null(resolving.Refusal);
        Assert.Contains(resolving.Steps, step => step is StartRunOf { Phase: PhaseName.Implement, ResolvingConflictOf: not null });
    }

    [Fact]
    public void A_queued_child_refused_a_merge_by_GitHub_conflicting_also_waits_for_a_Users_Resolve()
    {
        var child = Queued();

        child.Merge.HearMergeRefused(MergeRefusal.Conflicting, "It conflicts.", Flow, Now);

        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.PullRequestConflicting), (child.State, child.WaitingFor));
    }

    [Fact]
    public void A_queued_child_Sofa_could_not_merge_for_another_reason_waits_for_a_User_to_merge_it_on_GitHub()
    {
        var child = Queued();

        child.Merge.HearMergeRefused(MergeRefusal.NotMerged, "GitHub answered 403.", Flow, Now);
        var mergedByAUser = child.Merge.HearPullRequest(PullRequestOf(child, PullRequestState.Merged), Now);

        Assert.Contains(mergedByAUser, step => step is ChildDone);
        Assert.Equal(WorkItemState.Done, child.State);
    }

    [Fact]
    public void A_refusal_heard_by_a_child_no_longer_queued_changes_nothing()
    {
        var child = Queued();
        child.Merge.HearPullRequest(PullRequestOf(child, PullRequestState.Merged), Now);

        Assert.Empty(child.Merge.HearMergeRefused(MergeRefusal.HeadMoved, "Its head moved.", Flow, Now));
        Assert.Equal(WorkItemState.Done, child.State);
    }

    [Fact]
    public void Once_every_child_is_done_the_root_opens_its_pull_request_from_the_Integration_branch_and_waits_for_a_Users_merge()
    {
        var (root, _) = Split();

        var withOneLeft = root.Split.HearChildrenDone(1, 2, Flow, Now);
        var withNoneLeft = root.Split.HearChildrenDone(2, 2, Flow, Now);

        Assert.Empty(withOneLeft);
        Assert.Equal([new OpenRootPullRequest()], withNoneLeft);
        Assert.Equal(WorkItemState.AwaitsPullRequest, root.State);
        Assert.Empty(root.Split.HearChildrenDone(2, 2, Flow, Now));
    }

    [Fact]
    public void The_roots_pull_request_is_reported_once_when_it_opens_and_its_merge_into_the_main_branch_finishes_the_root()
    {
        var (root, _) = Split();
        root.Split.HearChildrenDone(2, 2, Flow, Now);
        var pullRequest = new WorkItemPullRequest("acme/web", 200, "https://github.com/acme/web/pull/200", PullRequestState.Open, true, "main");

        var opening = root.Merge.HearPullRequest(pullRequest, Now);
        var openingAgain = root.Merge.HearPullRequest(pullRequest, Now);
        var merging = root.Merge.HearPullRequest(pullRequest with { State = PullRequestState.Merged }, Now);

        Assert.Equal([new ReportRootPullRequest(pullRequest)], opening);
        Assert.Empty(openingAgain);
        Assert.Equal(WorkItemState.Done, root.State);
        Assert.Equal([new ReachMainBranch(), new ReportMerged(pullRequest with { State = PullRequestState.Merged })], merging);
    }
}
