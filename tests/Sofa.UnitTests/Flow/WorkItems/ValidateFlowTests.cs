using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class ValidateFlowTests : TestWorkItems
{
    private static readonly string Head = new('a', 40);
    private static readonly string NewHead = new('b', 40);
    private static readonly Guid Bo = Guid.NewGuid();
    private static readonly DateTimeOffset Later = Now.AddMinutes(10);
    private static readonly WorkItemPullRequest IntoMain = OpenPullRequest with { BaseBranch = "main" };
    private static readonly WorkItemPullRequest Merged = IntoMain with { State = PullRequestState.Merged };

    private static (WorkItem Root, IReadOnlyList<FlowStep> Showcased) Showcased(FlowOfAProject flow)
    {
        var root = InImplementOnTheSmallTrack(Opened(Ada), flow);
        root.Merge.HearPullRequest(IntoMain, Now);
        root.Showcase.HearHead(Head, flow, Now);
        Reviewed(root, flow);
        root.Showcase.HearPreview(new WorkItemPreview(PreviewState.Ready, Head, "https://aaaa.web.pages.dev", null, null), flow, Now);
        return (root, root.HearRunEnded(Finishing(root, "showcased"), flow, Now));
    }

    private static WorkItem AwaitingAnAccept() => Showcased(Gated).Root;

    private static WorkItem Accepted()
    {
        var root = AwaitingAnAccept();
        root.Validate.AcceptAt(Head, Bo, Later);
        return root;
    }

    private static WorkItem MergedByItselfUnverified()
    {
        var root = Showcased(Autonomous).Root;
        root.Merge.HearPullRequest(Merged, Later);
        return root;
    }

    [Fact]
    public void Under_Gated_a_showcased_root_enters_Validate_and_waits_for_a_Users_Accept_of_the_head_it_was_shown_at()
    {
        var (root, showcased) = Showcased(Gated);

        var awaiting = Assert.Single(showcased.OfType<AwaitUser>());
        Assert.Equal(new EnterPhase(PhaseName.Validate), showcased.SkipWhile(s => s is not EnterPhase).First());
        Assert.Equal(WaitKind.Validation, awaiting.Kind);
        Assert.Equal("Validate DEMO-1: its Validation guide and its Preview show what changed at aaaaaaa. Accept it to merge it into the main branch, or file a Correction.",
            awaiting.Why);
        Assert.Equal((WorkItemState.AwaitsValidation, PhaseName.Validate, Head), (root.State, root.Phase, root.ValidatingHead));
        Assert.Equal(new ValidationDetails(ValidationMode.Gated, false, Head, null, null, false), root.Validate.DetailsIn(Gated));
    }

    [Fact]
    public void Where_the_Project_has_no_Previews_a_root_enters_Validate_once_its_Review_ends()
    {
        var root = InImplementOnTheSmallTrack(Opened(Ada), GatedWithoutPreviews);
        root.Merge.HearPullRequest(IntoMain, Now);

        var reviewed = Reviewed(root, GatedWithoutPreviews);

        Assert.Contains(new EnterPhase(PhaseName.Validate), reviewed);
        Assert.DoesNotContain(new EnterPhase(PhaseName.Showcase), reviewed);
        Assert.Equal(WorkItemState.AwaitsValidation, root.State);
        Assert.Contains("its pull request shows what changed", root.WaitingBecause);
    }

    [Fact]
    public void An_Accept_at_the_head_it_was_shown_at_queues_its_merge_there_and_waits_for_it_in_the_delegating_Users_Inbox()
    {
        var root = AwaitingAnAccept();
        var validateWait = root.WaitId!.Value;

        var accepted = root.Validate.AcceptAt(Head, Bo, Later);

        Assert.Null(accepted.Refusal);
        Assert.Equal(new FlowStep.StopAwaiting(validateWait), accepted.Steps[0]);
        Assert.Equal(new QueueToMerge(IntoMain, Head), accepted.Steps[1]);
        Assert.Equal(WaitKind.AcceptedToMerge, Assert.IsType<AwaitUser>(accepted.Steps[2]).Kind);
        Assert.Equal(new ReportValidation(ValidationReportKind.Accepted, Head, Bo), accepted.Steps[3]);
        Assert.Equal(WorkItemState.QueuedToMerge, root.State);
        Assert.Equal(new AcceptDetails(Head, Bo, null, Later), root.Validate.Accept);
    }

    [Fact]
    public void An_Accept_at_another_head_than_the_one_shown_is_refused()
    {
        var root = AwaitingAnAccept();

        var accepted = root.Validate.AcceptAt(NewHead, Bo, Later);

        Assert.Equal("DEMO-1 waits for Validation at aaaaaaa, not bbbbbbb: look at it again.", accepted.Refusal);
        Assert.Equal(WorkItemState.AwaitsValidation, root.State);
        Assert.Null(root.Validate.Accept);
    }

    [Fact]
    public void Sofas_merge_of_an_accepted_root_finishes_it_Accepted_by_whoever_accepted_it_with_nothing_left_waiting()
    {
        var root = Accepted();
        var mergeWait = root.WaitId!.Value;

        var merged = root.Merge.HearPullRequest(Merged, Later);

        Assert.Equal([new FlowStep.StopAwaiting(mergeWait), new ReachMainBranch(), new ReportMerged(Merged)], merged);
        Assert.Equal((WorkItemState.Done, ValidationStanding.Accepted, Bo), (root.State, root.Validation, root.AcceptedByUserId));
        Assert.Null(root.Waiting);
    }

    [Fact]
    public void An_Accept_withdrawn_before_its_merge_starts_takes_the_root_off_the_queue_and_waits_for_Validation_again()
    {
        var root = Accepted();
        var mergeWait = root.WaitId!.Value;

        var withdrawn = root.Validate.Withdraw(Bo, Gated, Later);

        Assert.Null(withdrawn.Refusal);
        Assert.Equal([new FlowStep.StopAwaiting(mergeWait), new Unqueue(IntoMain)], withdrawn.Steps.Take(2));
        Assert.Equal(WaitKind.Validation, Assert.IsType<AwaitUser>(withdrawn.Steps[2]).Kind);
        Assert.Equal(new ReportValidation(ValidationReportKind.Withdrawn, Head, Bo), withdrawn.Steps[3]);
        Assert.Equal(WorkItemState.AwaitsValidation, root.State);
        Assert.Null(root.Validate.Accept);
    }

    [Fact]
    public void An_Accept_is_no_longer_withdrawn_once_its_merge_started()
    {
        var root = Accepted();
        root.Validate.HearMergeStarted(Later);

        var withdrawn = root.Validate.Withdraw(Bo, Gated, Later);

        Assert.Equal("DEMO-1's merge has started, so its Accept can no longer be withdrawn.", withdrawn.Refusal);
        Assert.True(root.Validate.DetailsIn(Gated)!.MergeStarted);
    }

    [Fact]
    public void A_head_moved_since_the_Accept_voids_it_and_sends_the_root_back_to_Showcase_for_the_new_head()
    {
        var root = Accepted();
        var mergeWait = root.WaitId!.Value;

        var moved = root.Showcase.HearHead(NewHead, Gated, Later);

        Assert.Equal([new Unqueue(IntoMain), new FlowStep.StopAwaiting(mergeWait), new EnterPhase(PhaseName.Showcase), new WaitForThePreview(Later)], moved);
        Assert.Equal((WorkItemState.AwaitsPreview, NewHead), (root.State, root.Head));
        Assert.Null(root.Validate.Accept);
    }

    [Fact]
    public void A_merge_refused_as_its_head_moved_voids_the_Accept_and_showcases_the_head_GitHub_named()
    {
        var root = Accepted();

        var refused = root.Merge.HearMergeRefused(MergeRefusal.HeadMoved, "Its head moved.", Gated, Later, NewHead);

        Assert.Equal([new EnterPhase(PhaseName.Showcase), new WaitForThePreview(Later)], refused.SkipWhile(s => s is not EnterPhase));
        Assert.Equal((WorkItemState.AwaitsPreview, NewHead), (root.State, root.Head));
        Assert.Null(root.Validate.Accept);
    }

    [Fact]
    public void A_merge_refused_for_a_conflict_voids_the_Accept_and_goes_to_the_Integrator()
    {
        var root = Accepted();

        var refused = root.Merge.HearMergeRefused(MergeRefusal.Conflicting, "It no longer merges into main.", Gated, Later);

        Assert.Contains(new EnterPhase(PhaseName.Integrate), refused);
        Assert.Contains(refused, s => s is StartRunOf { Phase: PhaseName.Integrate });
        Assert.Equal(WorkItemState.Running, root.State);
        Assert.Null(root.Validate.Accept);
    }

    [Fact]
    public void A_root_awaiting_its_Accept_whose_pull_request_conflicts_settles_its_wait_and_goes_to_the_Integrator()
    {
        var root = AwaitingAnAccept();
        var validateWait = root.WaitId!.Value;

        var conflicting = root.Merge.HearWhetherItMerges(IntoMain, merges: false, Later, Gated);

        Assert.Equal(new FlowStep.StopAwaiting(validateWait), conflicting[0]);
        Assert.Contains(new EnterPhase(PhaseName.Integrate), conflicting);
    }

    [Fact]
    public void A_merge_GitHub_won_t_make_waits_for_a_User_to_merge_it_on_GitHub()
    {
        var root = Accepted();

        root.Merge.HearMergeRefused(MergeRefusal.NotMerged, "GitHub answered 405 to merging it: review required.", Gated, Later);

        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.MergeRefused), (root.State, root.WaitingFor));
        Assert.Equal("Sofa couldn't merge its pull request https://github.com/acme/demo/pull/7 into the main branch: GitHub answered 405 to merging it: review required. Merge it there on GitHub to go on.",
            root.WaitingBecause);
    }

    [Fact]
    public void Under_Autonomous_Flow_queues_the_merge_as_the_root_enters_Validate_with_nothing_in_the_Inbox()
    {
        var (root, showcased) = Showcased(Autonomous);

        Assert.Equal([new EnterPhase(PhaseName.Validate), new QueueToMerge(IntoMain, Head)], showcased.SkipWhile(s => s is not EnterPhase));
        Assert.Equal(WorkItemState.QueuedToMerge, root.State);
        Assert.Null(root.Waiting);
    }

    [Fact]
    public void Sofas_merge_under_Autonomous_finishes_the_root_Unverified_and_Validate_waits_in_the_Inbox_until_a_User_Accepts_it()
    {
        var root = MergedByItselfUnverified();
        var validateWait = root.WaitId!.Value;

        var accepted = root.Validate.AcceptAt(Head, Bo, Later);

        Assert.Equal([new FlowStep.StopAwaiting(validateWait), new ReportValidation(ValidationReportKind.Accepted, Head, Bo)], accepted.Steps);
        Assert.Equal((WorkItemState.Done, ValidationStanding.Accepted), (root.State, root.Validation));
        Assert.Null(root.Waiting);
    }

    [Fact]
    public void A_root_merged_Unverified_waits_with_Validate_in_the_Inbox()
    {
        var root = Showcased(Autonomous).Root;

        var merged = root.Merge.HearPullRequest(Merged, Later);

        var awaiting = Assert.IsType<AwaitUser>(merged[^1]);
        Assert.Equal(WaitKind.Validation, awaiting.Kind);
        Assert.Equal("Validate DEMO-1: it merged into the main branch Unverified, under Autonomous. Accept it, or file a Correction.", awaiting.Why);
        Assert.Equal((WorkItemState.Done, ValidationStanding.Unverified), (root.State, root.Validation));
    }

    [Fact]
    public void A_Users_merge_on_GitHub_finishes_the_root_Accepted_by_the_User_linked_to_their_account_or_by_their_login()
    {
        var linked = AwaitingAnAccept();
        var unlinked = AwaitingAnAccept();

        linked.Merge.HearPullRequest(Merged, Later, Gated, new MergedBy(Bo, "bo-gh"));
        unlinked.Merge.HearPullRequest(Merged, Later, Gated, new MergedBy(null, "cy-gh"));

        Assert.Equal((ValidationStanding.Accepted, Bo, "bo-gh", Head), (linked.Validation, linked.AcceptedByUserId, linked.AcceptedByGitHubLogin, linked.AcceptedHead));
        Assert.Equal((ValidationStanding.Accepted, (Guid?)null, "cy-gh"), (unlinked.Validation, unlinked.AcceptedByUserId, unlinked.AcceptedByGitHubLogin));
        Assert.Null(linked.Waiting);
    }

    [Fact]
    public void A_Users_merge_on_GitHub_while_Sofa_merges_under_Autonomous_still_counts_as_their_Accept()
    {
        var root = Showcased(Autonomous).Root;

        root.Merge.HearPullRequest(Merged, Later, Autonomous, new MergedBy(Bo, "bo-gh"));

        Assert.Equal((ValidationStanding.Accepted, Bo), (root.Validation, root.AcceptedByUserId));
        Assert.Null(root.Waiting);
    }

    [Fact]
    public void Choosing_Autonomous_for_a_root_awaiting_its_Accept_queues_its_merge_at_once()
    {
        var root = AwaitingAnAccept();
        var validateWait = root.WaitId!.Value;

        var chosen = root.Validate.Choose(ValidationMode.Autonomous, Gated, Later);

        Assert.Equal([new FlowStep.StopAwaiting(validateWait), new QueueToMerge(IntoMain, Head)], chosen.Steps);
        Assert.Equal((WorkItemState.QueuedToMerge, ValidationMode.Autonomous), (root.State, root.Validate.ModeIn(Gated)));
        Assert.True(root.Validate.DetailsIn(Gated)!.ModeChosenForTheRequest);
    }

    [Fact]
    public void Choosing_Gated_for_a_root_queued_under_Autonomous_takes_it_off_the_queue_until_a_User_Accepts_it()
    {
        var root = Showcased(Autonomous).Root;

        var chosen = root.Validate.Choose(ValidationMode.Gated, Autonomous, Later);

        Assert.Equal(new Unqueue(IntoMain), chosen.Steps[0]);
        Assert.Equal(WaitKind.Validation, Assert.IsType<AwaitUser>(chosen.Steps[1]).Kind);
        Assert.Equal(WorkItemState.AwaitsValidation, root.State);
    }

    [Fact]
    public void A_Project_changing_its_mode_moves_a_waiting_root_that_chose_none_of_its_own()
    {
        var root = AwaitingAnAccept();

        var following = root.Validate.FollowTheMode(Autonomous, Later);

        Assert.Contains(new QueueToMerge(IntoMain, Head), following);
        Assert.Equal(WorkItemState.QueuedToMerge, root.State);
    }

    [Fact]
    public void A_label_taken_off_the_issue_returns_the_root_to_its_Projects_mode_only_when_it_chose_that_mode()
    {
        var root = AwaitingAnAccept();
        root.Validate.HearLabelled(ValidationMode.Autonomous, removed: false, Gated, Later);

        var otherRemoved = root.Validate.HearLabelled(ValidationMode.Gated, removed: true, Gated, Later);
        var chosenRemoved = root.Validate.HearLabelled(ValidationMode.Autonomous, removed: true, Gated, Later);

        Assert.Empty(otherRemoved);
        Assert.Null(root.ValidationModeChosen);
        Assert.Contains(chosenRemoved, s => s is Unqueue);
        Assert.Equal(WorkItemState.AwaitsValidation, root.State);
    }

    [Fact]
    public void A_done_root_keeps_its_mode_and_a_child_takes_its_roots()
    {
        var done = Accepted();
        done.Merge.HearPullRequest(Merged, Later);
        var child = Queued(Gated);

        Assert.Equal("DEMO-1 is done; its Validation mode no longer changes anything.", done.Validate.Choose(ValidationMode.Autonomous, Gated, Later).Refusal);
        Assert.Equal("WEB-14 follows its root's Validation mode.", child.Validate.Choose(ValidationMode.Autonomous, Gated, Later).Refusal);
        Assert.Equal("WEB-14 is validated with its root.", child.Validate.AcceptAt(Head, Bo, Later).Refusal);
        Assert.Null(child.Validate.DetailsIn(Gated));
    }

    [Fact]
    public void A_roots_pull_request_into_another_branch_than_the_main_one_leaves_it_waiting_for_one_into_it()
    {
        var root = InImplementOnTheSmallTrack(Opened(Ada), GatedWithoutPreviews);
        Reviewed(root, GatedWithoutPreviews);

        var intoRelease = root.Merge.HearPullRequest(IntoMain with { IntoDefaultBranch = false, BaseBranch = "release" }, Now, GatedWithoutPreviews);

        Assert.DoesNotContain(new EnterPhase(PhaseName.Validate), intoRelease);
        Assert.Equal(WorkItemState.AwaitsPullRequest, root.State);
    }

    [Fact]
    public void A_split_roots_pull_request_opened_while_it_waits_in_Integrate_enters_Validate()
    {
        var (root, _) = Split(GatedWithoutPreviews, SettingsPage, ThemeSwitch);
        root.Split.HearChildrenDone(2, 2, GatedWithoutPreviews, Now);

        var opened = root.Merge.HearPullRequest(IntoMain, Now, GatedWithoutPreviews);

        Assert.Equal([new CloseTheIssueOnMerge(IntoMain), new ReportRootPullRequest(IntoMain), new EnterPhase(PhaseName.Validate)], opened.Take(3));
        Assert.Equal((WorkItemState.AwaitsValidation, PhaseName.Validate), (root.State, root.Phase));
    }
}
