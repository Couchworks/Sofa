using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class FollowUpFlowTests : TestRoots
{
    private static readonly RaisedFinding Rename = new("Rename the helper", "`doIt` says nothing.", Blocking: false, "src/list.ts", 3, 4);

    private static WorkItem SettledAsAFollowUp()
    {
        var root = Root(13);
        root.ValidationModeChosen = ValidationMode.Autonomous;
        InImplementOnTheSmallTrack(root, Autonomous);
        root.HearRunEnded(Finishing(root, "implemented"), Autonomous, Now);
        foreach (var reviewer in root.RunsUnderWay.ToList())
        {
            root.HearRunEnded(Finishing(root, reviewer.RunId, "reviewed", reviewer.AgentId == CorrectnessReviewer ? [Rename] : []), Autonomous, Now);
        }

        root.HearRunEnded(Finishing(root, UnderWay(root), "settled", settlements: [new SettlementOfAFinding(1, Settlements.FollowUp, "Not this change's.")]),
            Autonomous, Now);
        return root;
    }

    private static WorkItem PlannedFollowUp(WorkItem root)
    {
        var followUp = WorkItemFollowUp.Of(root, root, 1, 14, Later);
        followUp.Begin(Autonomous, Later);
        followUp.HearRunEnded(Finishing(followUp, "planned"), Autonomous, Later);
        return followUp;
    }

    [Fact]
    public void A_Finding_settled_as_a_follow_up_becomes_a_root_of_the_same_Request_on_the_Small_Track_starting_at_Plan_with_the_Finding_as_its_title()
    {
        var root = SettledAsAFollowUp();

        var followUp = WorkItemFollowUp.Of(root, root, 1, 14, Later);
        var steps = followUp.Begin(Autonomous, Later);

        Assert.Equal(("WEB-14", 14, "Rename the helper"), (followUp.Key, followUp.Number, followUp.Title));
        Assert.Equal((root.RequestId, root.RequestUrl, root.ProjectId, root.WorkspaceId), (followUp.RequestId, followUp.RequestUrl, followUp.ProjectId, followUp.WorkspaceId));
        Assert.Equal((Ada, ValidationMode.Autonomous, (Guid?)null), (followUp.DelegatingUserId, followUp.ValidationModeChosen, followUp.ParentId));
        Assert.Equal((root.Id, 1, true), (followUp.FollowsUp, followUp.FollowsUpFinding, followUp.IsAFollowUp));
        Assert.Equal((PhaseName.Plan, Track.Small, WorkItemState.Running), (followUp.Phase, followUp.Track, followUp.State));
        Assert.Equal(new EnterPhase(PhaseName.Plan), steps[0]);
        var planning = Assert.IsType<StartRunOf>(steps[1]);
        Assert.Equal((PhaseName.Plan, Lead, PatternStep.Solo), (planning.Phase, planning.AgentId, planning.Step));
    }

    [Fact]
    public void A_follow_ups_plan_waits_Blocked_in_Plan_until_the_root_it_follows_up_has_merged_and_then_it_is_implemented()
    {
        var root = SettledAsAFollowUp();
        var followUp = PlannedFollowUp(root);

        Assert.Equal((WorkItemState.Blocked, PhaseName.Plan), (followUp.State, followUp.Phase));
        Assert.DoesNotContain(followUp.Runs, r => r.Phase == PhaseName.Implement);

        var steps = followUp.FollowUp.HearFollowedUpMerged(Autonomous, Later);

        Assert.Equal(new EnterPhase(PhaseName.Implement), steps[0]);
        Assert.Equal((WorkItemState.Running, PhaseName.Implement), (followUp.State, followUp.Phase));
        Assert.Empty(followUp.FollowUp.HearFollowedUpMerged(Autonomous, Later));
    }

    [Fact]
    public void A_follow_up_of_a_root_that_already_merged_goes_on_from_its_plan_to_Implement()
    {
        var root = SettledAsAFollowUp();
        root.Merge.HearPullRequest(Merged, Now);

        var followUp = PlannedFollowUp(root);

        Assert.Equal(WorkItemState.Done, root.State);
        Assert.Equal((WorkItemState.Running, PhaseName.Implement), (followUp.State, followUp.Phase));
    }

    [Fact]
    public void A_follow_up_of_a_childs_Finding_waits_for_the_childs_root_and_names_the_child_it_came_from()
    {
        var (root, children) = Split(Autonomous, SettingsPage, ThemeSwitch);
        children[1].Findings.Add(new Finding
        {
            WorkItemId = children[1].Id, Number = 2, Round = 1, RaisedByRunId = Guid.NewGuid(), Title = "Name the setting", Detail = "It has none.", RaisedAt = Now,
        });

        var followUp = WorkItemFollowUp.Of(children[1], root, 2, 16, Later);

        Assert.Equal((children[1].Id, 2, false, "Name the setting"), (followUp.FollowsUp, followUp.FollowsUpFinding, followUp.FollowedUpMerged, followUp.Title));
        Assert.Null(followUp.ParentId);
    }

    [Fact]
    public void A_follow_up_takes_no_Blocks_of_its_own()
    {
        var root = SettledAsAFollowUp();
        var followUp = WorkItemFollowUp.Of(root, root, 1, 14, Later);

        var refused = followUp.Blocks.Add(Root(20), [root, followUp]);

        Assert.Equal("WEB-14 is a follow-up: it waits for the root it follows up to merge, and takes no Blocks of its own.", refused.Refusal);
    }

    [Fact]
    public void A_follow_up_made_as_a_Work_Item_is_kept_on_its_Finding_and_reported_once()
    {
        var root = SettledAsAFollowUp();

        var reported = root.Review.HearFollowUpMade(1, "WEB-14");
        var again = root.Review.HearFollowUpMade(1, "WEB-14");

        Assert.Equal("WEB-14", root.Findings.Single().FollowUpKey);
        Assert.Equal([new ReportReview()], reported);
        Assert.Empty(again);
    }

    [Fact]
    public void A_Request_is_done_once_every_one_of_its_roots_is_and_only_its_last_root_still_open_names_its_issue_to_close()
    {
        var merged = MergedRoot(13);
        var open = Root(14);
        var other = Root(15);

        Assert.True(RequestRoots.Done([merged]));
        Assert.False(RequestRoots.Done([merged, open]));
        Assert.Same(open, RequestRoots.LastStillOpen([merged, open]));
        Assert.Null(RequestRoots.LastStillOpen([merged, open, other]));
        Assert.Null(RequestRoots.LastStillOpen([merged]));
    }
}
