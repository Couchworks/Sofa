using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class SplitFlowTests : TestWorkItems
{
    private static WorkItem Planned(params PlannedChild[] children) => TestWorkItems.Planned(WithAReview, children);

    private static (WorkItem Root, List<WorkItem> Children) Split(params PlannedChild[] children) => TestWorkItems.Split(WithAReview, children);

    private static WorkItemPullRequest MergedPullRequestOf(WorkItem child) => PullRequestOf(child, PullRequestState.Merged);

    private static IReadOnlyList<FlowStep> Merging(WorkItem child)
    {
        Reviewed(child, WithAReview);
        return child.Merge.HearPullRequest(MergedPullRequestOf(child), Now);
    }

    [Fact]
    public void A_roots_children_read_its_last_Spec_and_its_last_Plan_and_nothing_of_its_Triage()
    {
        var (root, _) = Split(SettingsPage, ThemeSwitch);

        Assert.Equal(
            [root.PhaseEnds.Last(e => e.Phase == PhaseName.Spec).RunId, root.PhaseEnds.Last(e => e.Phase == PhaseName.Plan).RunId],
            root.Split.RunsItsChildrenRead);
        Assert.DoesNotContain(root.PhaseEnds.Single(e => e.Phase == PhaseName.Triage).RunId, root.Split.RunsItsChildrenRead);
    }

    [Fact]
    public void The_plan_waits_at_its_Gate_with_the_children_it_lists()
    {
        var root = Planned(SettingsPage, ThemeSwitch, FontSize);

        Assert.Equal((WorkItemState.AwaitsApproval, PhaseName.Plan), (root.State, root.Phase));
        Assert.Equal([SettingsPage, ThemeSwitch, FontSize], root.Split.ChildrenOfThePlan);
    }

    [Fact]
    public void Approving_a_plan_of_children_splits_the_Work_Item_which_waits_for_them_and_starts_nothing_itself()
    {
        var root = Planned(SettingsPage, ThemeSwitch, FontSize);

        var approving = root.Approve(PhaseName.Plan, Ada, Now, WithAReview);

        Assert.Null(approving.Refusal);
        var plan = root.PhaseEnds.Last().RunId;
        Assert.Equal([new FlowStep.StopAwaiting(plan), new LeaveThePlansGate(plan, PlanGateOutcome.Approved, Ada, []), new SplitInto(3)], approving.Steps);
        Assert.Equal((WorkItemState.AwaitsChildren, PhaseName.Plan), (root.State, root.Phase));
        Assert.Empty(root.RunsUnderWay);
    }

    [Fact]
    public void The_children_are_numbered_under_the_root_from_the_Projects_counter_with_their_Blocks()
    {
        var (root, children) = Split(SettingsPage, ThemeSwitch, FontSize);

        Assert.Equal(["WEB-14", "WEB-15", "WEB-16"], children.Select(c => c.Key));
        Assert.Equal([14, 15, 16], children.Select(c => c.Number));
        Assert.Equal(["Settings page", "Theme switch", "Font size"], children.Select(c => c.Title));
        Assert.All(children, c => Assert.Equal((root.Id, root.RequestId, root.ProjectId, Ada, Track.Full),
            (c.ParentId!.Value, c.RequestId, c.ProjectId, c.DelegatingUserId!.Value, c.Track!.Value)));
        Assert.Equal([1, 2, 3], children.Select(c => c.PlaceInPlan!.Value));
        Assert.Equal("The choice of font size.", children[2].Covers);
        Assert.Equal(["The font size applies everywhere."], children[2].AcceptanceCriteria);
        Assert.Equal([[], [], [children[0].Id]], children.Select(c => c.BlockedBy));
    }

    [Fact]
    public void A_child_blocked_by_nothing_starts_Implement_and_one_blocked_waits_for_its_Blocks()
    {
        var (_, children) = Split(SettingsPage, ThemeSwitch, FontSize);

        var starting = children.Select(c => c.Begin(WithAReview, Now)).ToList();

        Assert.Equal([new EnterPhase(PhaseName.Implement), new StartRunOf(PhaseName.Implement, UnderWay(children[0]), Builder)], starting[0]);
        Assert.Equal((WorkItemState.Running, PhaseName.Implement), (children[1].State, children[1].Phase));
        Assert.Empty(starting[2]);
        Assert.Equal((WorkItemState.Blocked, (PhaseName?)null), (children[2].State, children[2].Phase));
    }

    [Fact]
    public void A_childs_Implement_reports_nothing_on_the_roots_issue()
    {
        var (_, children) = Split(SettingsPage, ThemeSwitch);
        children[0].Begin(WithAReview, Now);

        var implementing = children[0].HearRunEnded(Finishing(children[0], "implemented"), WithAReview, Now);

        Assert.DoesNotContain(implementing, step => step is ReportPhase);
        Assert.Equal(PhaseName.Review, children[0].Phase);
    }

    [Fact]
    public void A_childs_merged_pull_request_finishes_the_child_alone_without_reaching_the_main_branch()
    {
        var (_, children) = Split(SettingsPage, ThemeSwitch);
        children[0].Begin(WithAReview, Now);

        var merging = Merging(children[0]);

        Assert.Equal(WorkItemState.Done, children[0].State);
        Assert.Contains(new ChildDone(), merging);
        Assert.DoesNotContain(merging, step => step is ReachMainBranch or ReportMerged);
    }

    [Fact]
    public void A_blocked_child_starts_Implement_once_every_child_blocking_it_is_done()
    {
        var (_, children) = Split(SettingsPage, ThemeSwitch, new PlannedChild("Font size", "The choice.", BlockedBy: [1, 2]));
        children.ForEach(c => c.Begin(WithAReview, Now));

        Merging(children[0]);
        var withOneBlockerLeft = children[2].Split.HearSiblingsDone([.. children.Where(c => c.State == WorkItemState.Done).Select(c => c.Id)], WithAReview, Now);
        Merging(children[1]);
        var withNoneLeft = children[2].Split.HearSiblingsDone([.. children.Where(c => c.State == WorkItemState.Done).Select(c => c.Id)], WithAReview, Now);

        Assert.Empty(withOneBlockerLeft);
        Assert.Equal([new EnterPhase(PhaseName.Implement), new StartRunOf(PhaseName.Implement, UnderWay(children[2]), Builder)], withNoneLeft);
        Assert.Empty(children[2].Split.HearSiblingsDone([children[0].Id, children[1].Id], WithAReview, Now));
    }

    [Fact]
    public void The_root_opens_its_pull_request_once_every_child_is_done()
    {
        var (root, children) = Split(SettingsPage, ThemeSwitch);
        children.ForEach(c => c.Begin(WithAReview, Now));

        Merging(children[0]);
        var withOneLeft = root.Split.HearChildrenDone(children.Count(c => c.State == WorkItemState.Done), children.Count, WithAReview, Now);
        Merging(children[1]);
        var withNoneLeft = root.Split.HearChildrenDone(children.Count(c => c.State == WorkItemState.Done), children.Count, WithAReview, Now);

        AssertTheRootAwaitsItsPullRequestOnceItsLastChildIsDone(root, withOneLeft, withNoneLeft, WithAReview);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void A_plan_of_one_child_or_none_sends_the_Work_Item_itself_through_Implement(int count)
    {
        var root = Planned([.. new[] { SettingsPage }.Take(count)]);

        var approving = root.Approve(PhaseName.Plan, Ada, Now, WithAReview);

        Assert.DoesNotContain(approving.Steps, step => step is SplitInto);
        Assert.Equal((WorkItemState.Running, PhaseName.Implement), (root.State, root.Phase));
    }

    [Fact]
    public void On_the_Small_Track_a_plan_of_children_splits_the_Work_Item_as_it_goes_on_Unverified()
    {
        var root = OpenedInWeb();
        root.Begin(WithAReview, Now);
        root.HearRunEnded(Finishing(root, "small"), WithAReview, Now);

        var planning = root.HearRunEnded(Finishing(root, "planned", [SettingsPage, ThemeSwitch]), WithAReview, Now);

        Assert.Contains(new SplitInto(2), planning);
        Assert.Equal(WorkItemState.AwaitsChildren, root.State);
        Assert.Equal(PhaseEndStanding.Unverified, root.PhaseEnds.Last().Standing);
    }

    [Fact]
    public void A_plan_sent_back_splits_by_the_children_of_its_new_version()
    {
        var root = Planned(SettingsPage, ThemeSwitch, FontSize);
        root.SendBack(PhaseName.Plan, Ada, "Leave the font size for later.", WithAReview, Now);
        root.HearRunEnded(Finishing(root, "planned", [SettingsPage, ThemeSwitch]), WithAReview, Now);

        var approving = root.Approve(PhaseName.Plan, Ada, Now, WithAReview);

        Assert.Contains(new SplitInto(2), approving.Steps);
        Assert.Equal(["Settings page", "Theme switch"], root.Split.Children(14, Now).Select(c => c.Title));
    }
}
