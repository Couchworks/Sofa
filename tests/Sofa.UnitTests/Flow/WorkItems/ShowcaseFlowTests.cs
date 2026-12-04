using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class ShowcaseFlowTests : TestWorkItems
{
    private static readonly string Head = new('a', 40);
    private static readonly string NewHead = new('b', 40);
    private const string Address = "https://aaaa.web.pages.dev";
    private const string NewAddress = "https://bbbb.web.pages.dev";
    private static readonly DateTimeOffset Later = Now.AddMinutes(30);

    private static WorkItemPreview ReadyAt(string commit, string address) => new(PreviewState.Ready, commit, address, null, null);

    private static WorkItemPreview FailedAt(string commit) => new(PreviewState.Failed, commit, null, "npm run build failed", "https://github.com/acme/demo/actions/runs/5");

    private static WorkItem Implemented(FlowOfAProject flow, string? head = null)
    {
        var root = InImplementOnTheSmallTrack(Opened(Ada), flow);
        root.Merge.HearPullRequest(OpenPullRequest, Now);
        if (head is not null)
        {
            root.Showcase.HearHead(head, flow, Now);
        }

        return root;
    }

    private static WorkItem AwaitingItsPreview(FlowOfAProject? flow = null)
    {
        var root = Implemented(flow ?? WithAShowcase, Head);
        Reviewed(root, flow ?? WithAShowcase);
        return root;
    }

    private static WorkItem Showcasing()
    {
        var root = AwaitingItsPreview();
        root.Showcase.HearPreview(ReadyAt(Head, Address), WithAShowcase, Now);
        return root;
    }

    private static WorkItem Showcased()
    {
        var root = Showcasing();
        root.HearRunEnded(Finishing(root, "showcased"), WithAShowcase, Now);
        return root;
    }

    private static WorkItem ShowcasedAndStillConflictingAfterItsIntegrators()
    {
        var root = Showcased();
        for (var integration = 0; integration < WorkItemMerge.MostIntegrationsInARow; integration++)
        {
            root.Merge.HearWhetherItMerges(OpenPullRequest, merges: false, Now, WithAShowcase);
            root.HearRunEnded(Finishing(root, "integrated"), WithAShowcase, Now);
        }

        root.Merge.HearWhetherItMerges(OpenPullRequest, merges: false, Now, WithAShowcase);
        return root;
    }

    private static WorkItem AwaitingAUserForItsPreview()
    {
        var root = AwaitingItsPreview();
        root.Showcase.HearTheWaitRanOut(Now, TimeSpan.FromMinutes(30), Later);
        return root;
    }

    [Fact]
    public void An_unsplit_root_whose_Review_ends_enters_Showcase_and_waits_for_the_Preview_of_its_head()
    {
        var root = Implemented(WithAShowcase, Head);

        var reviewed = Reviewed(root, WithAShowcase);

        Assert.Equal([new EnterPhase(PhaseName.Showcase), new WaitForThePreview(Now)], reviewed.SkipWhile(s => s is not EnterPhase { Phase: PhaseName.Showcase }));
        Assert.Equal((WorkItemState.AwaitsPreview, PhaseName.Showcase, Now), (root.State, root.Phase, root.AwaitingPreviewSince));
        Assert.Null(root.Waiting);
    }

    [Fact]
    public void A_Project_naming_no_Preview_environment_skips_Showcase_and_the_root_awaits_its_pull_request_after_its_Review()
    {
        var root = Implemented(WithAShowcaseButNoPreviews, Head);

        var reviewed = Reviewed(root, WithAShowcaseButNoPreviews);

        Assert.DoesNotContain(reviewed, s => s is EnterPhase { Phase: PhaseName.Showcase });
        Assert.Equal((WorkItemState.AwaitsPullRequest, PhaseName.Review), (root.State, root.Phase));
    }

    [Fact]
    public void A_child_never_enters_Showcase_however_its_head_moves()
    {
        var child = Queued(WithAShowcase);

        Assert.Empty(child.Showcase.HearHead(Head, WithAShowcase, Now));
        Assert.Null(child.Head);
        Assert.Equal(WorkItemState.QueuedToMerge, child.State);
    }

    [Fact]
    public void A_Preview_of_the_head_already_ready_starts_the_Showcaser_at_once_with_its_address()
    {
        var root = Implemented(WithAShowcase, Head);
        root.HearPreview(ReadyAt(Head, Address));

        var reviewed = Reviewed(root, WithAShowcase);

        Assert.Contains(new StartRunOf(PhaseName.Showcase, UnderWay(root), Showcaser), reviewed);
        Assert.Equal((WorkItemState.Running, Head, Address), (root.State, root.ShowcasingCommit, root.ShowcasingAddress));
    }

    [Fact]
    public void The_Preview_of_the_head_becoming_ready_while_the_root_waits_starts_the_Showcaser()
    {
        var root = AwaitingItsPreview();

        var ready = root.Showcase.HearPreview(ReadyAt(Head, Address), WithAShowcase, Now);

        Assert.Equal([new StartRunOf(PhaseName.Showcase, UnderWay(root), Showcaser)], ready);
        Assert.Equal((WorkItemState.Running, Address), (root.State, root.ShowcasingAddress));
        Assert.Null(root.AwaitingPreviewSince);
    }

    [Fact]
    public void A_Preview_of_another_commit_leaves_the_root_waiting_for_its_heads()
    {
        var root = AwaitingItsPreview();

        var ready = root.Showcase.HearPreview(ReadyAt(NewHead, NewAddress), WithAShowcase, Now);

        Assert.Empty(ready);
        Assert.Equal(WorkItemState.AwaitsPreview, root.State);
    }

    [Fact]
    public void A_root_whose_head_Flow_has_not_heard_takes_the_commit_of_the_first_Preview_it_hears_as_its_head()
    {
        var root = Implemented(WithAShowcase);
        Reviewed(root, WithAShowcase);

        var ready = root.Showcase.HearPreview(ReadyAt(Head, Address), WithAShowcase, Now);

        Assert.Contains(new StartRunOf(PhaseName.Showcase, UnderWay(root), Showcaser), ready);
        Assert.Equal(Head, root.Head);
    }

    [Fact]
    public void A_failed_Preview_of_the_head_waits_for_the_delegating_User_saying_why()
    {
        var root = AwaitingItsPreview();

        var failed = root.Showcase.HearPreview(FailedAt(Head), WithAShowcase, Now);

        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.PreviewNotReady), (root.State, root.Waiting?.Kind));
        Assert.Contains("npm run build failed", root.Waiting!.Why);
        Assert.Equal([new AwaitUser(root.Waiting.WaitId, WaitKind.PreviewNotReady, root.Waiting.Why, "https://github.com/acme/demo/actions/runs/5")], failed);
    }

    [Fact]
    public void No_Preview_within_its_wait_leaves_the_root_waiting_for_the_delegating_User_and_a_wait_already_over_changes_nothing()
    {
        var root = AwaitingItsPreview();

        var ranOut = root.Showcase.HearTheWaitRanOut(Now, TimeSpan.FromMinutes(30), Later);
        var again = root.Showcase.HearTheWaitRanOut(Now, TimeSpan.FromMinutes(30), Later);

        Assert.Single(ranOut, s => s is AwaitUser { Kind: WaitKind.PreviewNotReady });
        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.PreviewNotReady), (root.State, root.Waiting?.Kind));
        Assert.Equal($"No Preview of {Head[..7]} came within 30 minutes. Retry to wait for it again, or go on without a Preview.", root.Waiting!.Why);
        Assert.Empty(again);
    }

    [Fact]
    public void A_wait_begun_before_the_head_moved_doesnt_end_the_wait_for_the_new_heads_Preview()
    {
        var root = AwaitingItsPreview();
        root.Showcase.HearHead(NewHead, WithAShowcase, Now.AddMinutes(10));

        Assert.Empty(root.Showcase.HearTheWaitRanOut(Now, TimeSpan.FromMinutes(30), Later));
        Assert.Equal((WorkItemState.AwaitsPreview, Now.AddMinutes(10)), (root.State, root.AwaitingPreviewSince));
    }

    [Fact]
    public void A_wait_begun_between_two_microseconds_starts_on_the_microsecond_Postgres_keeps_so_its_end_is_still_heard()
    {
        var root = AwaitingItsPreview();

        var waiting = root.Showcase.HearHead(NewHead, WithAShowcase, Now.AddTicks(7));

        Assert.Equal([new WaitForThePreview(Now)], waiting);
        Assert.Equal(Now, root.AwaitingPreviewSince);
        Assert.Single(root.Showcase.HearTheWaitRanOut(Now, TimeSpan.FromMinutes(30), Later));
    }

    [Fact]
    public void Retry_waits_for_the_Preview_again()
    {
        var root = AwaitingAUserForItsPreview();
        var waitId = root.Waiting!.WaitId;

        var retried = root.Showcase.Retry(WithAShowcase, Later);

        Assert.Null(retried.Refusal);
        Assert.Equal([new FlowStep.StopAwaiting(waitId), new WaitForThePreview(Later)], retried.Steps);
        Assert.Equal((WorkItemState.AwaitsPreview, Later), (root.State, root.AwaitingPreviewSince));
    }

    [Fact]
    public void Retry_after_a_failed_Preview_waits_for_another_deployment_rather_than_failing_at_once()
    {
        var root = AwaitingItsPreview();
        root.Showcase.HearPreview(FailedAt(Head), WithAShowcase, Now);

        var retried = root.Showcase.Retry(WithAShowcase, Later);

        Assert.Equal(WorkItemState.AwaitsPreview, root.State);
        Assert.Contains(new WaitForThePreview(Later), retried.Steps);
    }

    [Fact]
    public void Going_on_without_a_Preview_runs_the_Showcaser_on_the_code_alone()
    {
        var root = AwaitingAUserForItsPreview();

        var goingOn = root.Showcase.GoOnWithout(WithAShowcase, Later);

        Assert.Null(goingOn.Refusal);
        Assert.Contains(new StartRunOf(PhaseName.Showcase, UnderWay(root), Showcaser), goingOn.Steps);
        Assert.Equal((WorkItemState.Running, Head, (string?)null), (root.State, root.ShowcasingCommit, root.ShowcasingAddress));
    }

    [Fact]
    public void Retry_and_going_on_without_a_Preview_are_refused_unless_the_root_waits_for_a_User_over_its_Preview()
    {
        var root = AwaitingItsPreview();

        Assert.NotNull(root.Showcase.Retry(WithAShowcase, Later).Refusal);
        Assert.NotNull(root.Showcase.GoOnWithout(WithAShowcase, Later).Refusal);
        Assert.Equal(WorkItemState.AwaitsPreview, root.State);
    }

    [Fact]
    public void A_showcased_root_reports_its_guide_and_awaits_its_pull_request_in_Showcase()
    {
        var root = Showcasing();
        var runId = UnderWay(root);

        var showcased = root.HearRunEnded(Finishing(root, "showcased"), WithAShowcase, Now);

        Assert.Equal([new ReportPhase(PhaseName.Showcase, runId)], showcased);
        Assert.Equal((WorkItemState.AwaitsPullRequest, PhaseName.Showcase), (root.State, root.Phase));
        Assert.Equal(PhaseOutcomes.Showcased.Name, root.PhaseEnds.Last().Outcome);
    }

    [Fact]
    public void The_Showcasers_checks_are_the_roots_Validation_guide()
    {
        var root = Showcasing();
        var runId = UnderWay(root);
        var checks = new List<ShowcaseCheck> { new("The theme switches to dark.", Address, ["Open the page.", "Click the switch."], "dark.png") };

        root.HearRunEnded(Finishing(root, "showcased") with { Checks = checks }, WithAShowcase, Now);

        var guide = root.Showcase.Guide!;
        Assert.Equal((runId, Head, Address), (guide.RunId, guide.Commit, guide.PreviewAddress));
        Assert.Equivalent(checks, guide.Checks, strict: true);
    }

    [Fact]
    public void A_guide_from_before_the_head_moved_is_kept_as_an_earlier_one_beside_the_new_heads()
    {
        var root = Showcased();
        var firstRunId = root.Showcase.Guide!.RunId;
        root.Showcase.HearHead(NewHead, WithAShowcase, Later);
        root.Showcase.HearPreview(ReadyAt(NewHead, NewAddress), WithAShowcase, Later);

        root.HearRunEnded(Finishing(root, "showcased"), WithAShowcase, Later);

        Assert.Equal((NewHead, NewAddress), (root.Showcase.Guide!.Commit, root.Showcase.Guide.PreviewAddress));
        Assert.Equal([(firstRunId, Head, Address)], root.Showcase.EarlierGuides.Select(g => (g.RunId, g.Commit, g.PreviewAddress)));
    }

    [Fact]
    public void A_root_showcased_once_has_no_earlier_guide()
    {
        Assert.Empty(Showcased().Showcase.EarlierGuides);
    }

    [Fact]
    public void A_moved_head_sends_a_showcased_root_back_to_Showcase_for_the_new_heads_Preview()
    {
        var root = Showcased();

        var moved = root.Showcase.HearHead(NewHead, WithAShowcase, Later);

        Assert.Equal([new EnterPhase(PhaseName.Showcase), new WaitForThePreview(Later)], moved);
        Assert.Equal((WorkItemState.AwaitsPreview, NewHead), (root.State, root.Head));
    }

    [Fact]
    public void A_head_moving_while_the_Showcaser_runs_sends_the_root_back_to_Showcase_once_it_finishes()
    {
        var root = Showcasing();

        Assert.Empty(root.Showcase.HearHead(NewHead, WithAShowcase, Now));
        var showcased = root.HearRunEnded(Finishing(root, "showcased"), WithAShowcase, Later);

        Assert.Contains(new WaitForThePreview(Later), showcased);
        Assert.Equal(WorkItemState.AwaitsPreview, root.State);
    }

    [Fact]
    public void A_moved_head_while_the_root_waits_for_a_User_over_its_Preview_waits_for_the_new_heads_Preview()
    {
        var root = AwaitingAUserForItsPreview();
        var waitId = root.Waiting!.WaitId;

        var moved = root.Showcase.HearHead(NewHead, WithAShowcase, Later);

        Assert.Equal([new FlowStep.StopAwaiting(waitId), new WaitForThePreview(Later)], moved);
        Assert.Equal(WorkItemState.AwaitsPreview, root.State);
    }

    [Fact]
    public void The_same_head_heard_again_changes_nothing()
    {
        var root = Showcased();

        Assert.Empty(root.Showcase.HearHead(Head, WithAShowcase, Later));
        Assert.Equal(WorkItemState.AwaitsPullRequest, root.State);
    }

    [Fact]
    public void A_root_whose_pull_request_merges_while_it_waits_for_its_Preview_is_done()
    {
        var root = AwaitingItsPreview();

        var merged = root.Merge.HearPullRequest(OpenPullRequest with { State = PullRequestState.Merged }, Now);

        Assert.Contains(new ReachMainBranch(), merged);
        Assert.Equal(WorkItemState.Done, root.State);
    }

    [Fact]
    public void A_Showcaser_asking_a_Question_is_asked_again_on_the_same_Preview_once_answered()
    {
        var root = Showcasing();
        var questionId = Guid.NewGuid();
        root.HearRunEnded(Asking(root, questionId), WithAShowcase, Now);

        var answered = root.HearQuestionAnswered(questionId, WithAShowcase, Now);

        Assert.Contains(new StartRunOf(PhaseName.Showcase, UnderWay(root), Showcaser), answered);
        Assert.Equal(Address, root.ShowcasingAddress);
    }

    [Fact]
    public void A_showcased_unsplit_roots_conflict_goes_to_the_Integrator_whose_push_sends_it_back_to_Showcase_for_the_new_head()
    {
        var root = Showcased();

        var conflicting = root.Merge.HearWhetherItMerges(OpenPullRequest, merges: false, Now, WithAShowcase);
        var integratorRun = UnderWay(root);
        root.Showcase.HearHead(NewHead, WithAShowcase, Now);
        var integrated = root.HearRunEnded(Finishing(root, "integrated"), WithAShowcase, Later);

        Assert.Equal([new EnterPhase(PhaseName.Integrate), new StartRunOf(PhaseName.Integrate, integratorRun, Integrator)], conflicting);
        Assert.Equal([new EnterPhase(PhaseName.Showcase), new WaitForThePreview(Later)], integrated);
        Assert.Equal((WorkItemState.AwaitsPreview, NewHead), (root.State, root.Head));
    }

    [Fact]
    public void A_showcased_roots_conflict_left_to_a_User_and_resolved_on_GitHub_sends_it_back_to_Showcase_for_the_head_its_resolution_moved_to()
    {
        var root = ShowcasedAndStillConflictingAfterItsIntegrators();
        root.Showcase.HearHead(NewHead, WithAShowcase, Now);

        var merging = root.Merge.HearWhetherItMerges(OpenPullRequest, merges: true, Later, WithAShowcase);

        Assert.Contains(new EnterPhase(PhaseName.Showcase), merging);
        Assert.Equal((WorkItemState.AwaitsPreview, (WaitDetails?)null), (root.State, root.Waiting));
    }

    [Fact]
    public void A_root_whose_conflict_left_to_a_User_is_resolved_on_GitHub_without_its_head_moving_awaits_its_pull_request_again()
    {
        var root = ShowcasedAndStillConflictingAfterItsIntegrators();

        root.Merge.HearWhetherItMerges(OpenPullRequest, merges: true, Later, WithAShowcase);

        Assert.Equal((WorkItemState.AwaitsPullRequest, PhaseName.Integrate), (root.State, root.Phase));
    }

    [Fact]
    public void A_split_roots_last_child_done_opens_its_pull_request_and_enters_Showcase()
    {
        var (root, _) = Split(WithAShowcase, SettingsPage, ThemeSwitch);

        var done = root.Split.HearChildrenDone(2, 2, WithAShowcase, Now);
        var opened = root.Merge.HearPullRequest(OpenPullRequest, Now);

        Assert.Equal([new OpenRootPullRequest(), new EnterPhase(PhaseName.Showcase), new WaitForThePreview(Now)], done);
        Assert.Equal([new ReportRootPullRequest(OpenPullRequest)], opened);
        Assert.Equal((WorkItemState.AwaitsPreview, PhaseName.Showcase), (root.State, root.Phase));
    }

    [Fact]
    public void A_split_roots_conflict_while_it_waits_for_its_Preview_goes_to_the_Integrator_and_Showcase_follows_the_merge()
    {
        var (root, _) = Split(WithAShowcase, SettingsPage, ThemeSwitch);
        root.Split.HearChildrenDone(2, 2, WithAShowcase, Now);
        root.Merge.HearPullRequest(OpenPullRequest, Now);
        root.Showcase.HearHead(Head, WithAShowcase, Now);

        var conflicting = root.Merge.HearWhetherItMerges(OpenPullRequest, merges: false, Now, WithAShowcase);
        root.Showcase.HearHead(NewHead, WithAShowcase, Now);
        var integrated = root.HearRunEnded(Finishing(root, "integrated"), WithAShowcase, Later);

        Assert.Contains(new StartRunOf(PhaseName.Integrate, root.Runs.Single(r => r.Phase == PhaseName.Integrate).RunId, Integrator), conflicting);
        Assert.Equal([new EnterPhase(PhaseName.Showcase), new WaitForThePreview(Later)], integrated);
        Assert.Equal((WorkItemState.AwaitsPreview, NewHead), (root.State, root.Head));
    }
}
