using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class BlocksFlowTests : TestWorkItems
{
    private static readonly string Head = new('a', 40);
    private static readonly Guid Bo = Guid.NewGuid();
    private static readonly DateTimeOffset Later = Now.AddMinutes(10);
    private static readonly Guid Workspace = Guid.NewGuid();
    private static readonly Guid Project = Guid.NewGuid();
    private static readonly WorkItemPullRequest IntoMain = OpenPullRequest with { BaseBranch = "main" };
    private static readonly WorkItemPullRequest Merged = IntoMain with { State = PullRequestState.Merged };

    private static WorkItem Root(int number, params WorkItem[] blockedBy) => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = Workspace,
        ProjectId = Project,
        Number = number,
        Key = $"WEB-{number}",
        Title = $"Request {number}",
        RequestId = Guid.NewGuid(),
        RequestRepository = "acme/web",
        RequestNumber = 40 + number,
        RequestUrl = $"https://github.com/acme/web/issues/{40 + number}",
        DelegatingUserId = Ada,
        OpenedAt = Now,
        BlockedByRequests = [.. blockedBy.Select(b => b.RequestId)],
    };

    private static BlockingRequest[] AsBlockers(params WorkItem[] roots) => [.. roots.Select(BlockingRequest.Of)];

    private static IReadOnlyList<FlowStep> Planned(WorkItem root, FlowOfAProject flow, IReadOnlyList<PlannedChild>? children = null)
    {
        root.Begin(flow, Now);
        root.HearRunEnded(Finishing(root, "small"), flow, Now);
        return root.HearRunEnded(Finishing(root, "planned", children), flow, Now);
    }

    private static WorkItem BuiltOn(FlowOfAProject flow, params WorkItem[] blockers)
    {
        var root = Root(9, blockers);
        Planned(root, flow);
        root.Blocks.Hear(AsBlockers(blockers), false, flow, Now);
        root.Blocks.HearItsBranchMade([], flow, Now);
        return root;
    }

    private static IReadOnlyList<FlowStep> Showcase(WorkItem root, FlowOfAProject flow)
    {
        root.Merge.HearPullRequest(IntoMain, Now);
        root.Showcase.HearHead(Head, flow, Now);
        Reviewed(root, flow);
        root.Showcase.HearPreview(new WorkItemPreview(PreviewState.Ready, Head, "https://aaaa.web.pages.dev", null, null), flow, Now);
        return root.HearRunEnded(Finishing(root, "showcased"), flow, Now);
    }

    private static WorkItem InValidate(WorkItem root, FlowOfAProject flow)
    {
        InImplementOnTheSmallTrack(root, flow);
        Showcase(root, flow);
        return root;
    }

    private static WorkItem MergedRoot(int number)
    {
        var root = InValidate(Root(number), Autonomous);
        root.Merge.HearPullRequest(Merged, Now);
        return root;
    }

    [Fact]
    public void A_User_adds_a_Block_between_two_roots_kept_on_the_blocked_root_as_the_Request_blocking_it()
    {
        var blocker = Root(4);
        var root = Root(5);

        var adding = root.Blocks.Add(blocker, [blocker, root]);

        Assert.Null(adding.Refusal);
        Assert.Empty(adding.Steps);
        Assert.Equal([blocker.RequestId], root.BlockedByRequests);
    }

    [Fact]
    public void A_Block_that_would_close_a_cycle_is_refused_naming_the_Requests_it_goes_through()
    {
        var first = Root(4);
        var second = Root(5, first);
        var third = Root(6, second);

        var direct = first.Blocks.Add(second, [first, second, third]);
        var through = first.Blocks.Add(third, [first, second, third]);

        Assert.Equal("WEB-4 can't be blocked by WEB-5: WEB-5 is already blocked by WEB-4, so the Block would close a cycle.", direct.Refusal);
        Assert.Equal("WEB-4 can't be blocked by WEB-6: WEB-6 is already blocked by WEB-4 through WEB-5, so the Block would close a cycle.", through.Refusal);
        Assert.Empty(first.BlockedByRequests);
    }

    [Fact]
    public void A_Request_blocking_itself_one_blocking_it_twice_and_a_Block_on_a_root_whose_work_began_are_refused()
    {
        var blocker = Root(4);
        var root = Root(5, blocker);
        var begun = InImplementOnTheSmallTrack(Root(6), Gated);

        Assert.Equal("WEB-5 can't be blocked by itself.", root.Blocks.Add(root, [blocker, root]).Refusal);
        Assert.Equal("WEB-4 already blocks WEB-5.", root.Blocks.Add(blocker, [blocker, root]).Refusal);
        Assert.Equal("WEB-6's work has begun from the main branch, so it can no longer start from WEB-4's.",
            begun.Blocks.Add(blocker, [blocker, begun]).Refusal);
        Assert.Equal([blocker.RequestId], root.BlockedByRequests);
    }

    [Fact]
    public void A_blocked_Requests_Triage_and_Plan_run_at_once_and_it_waits_Blocked_before_Implement_while_a_Request_blocking_it_is_short_of_Validate()
    {
        var blocker = InImplementOnTheSmallTrack(Root(4), Gated);
        var root = Root(5, blocker);

        var planned = Planned(root, Gated);
        var heard = root.Blocks.Hear(AsBlockers(blocker), false, Gated, Now);

        Assert.Equal(new CheckTheBlockers(), planned[^1]);
        Assert.DoesNotContain(planned, s => s is StartRunOf);
        Assert.Empty(heard);
        Assert.Equal((WorkItemState.Blocked, PhaseName.Plan), (root.State, root.Phase));
    }

    [Fact]
    public void Once_every_Request_blocking_it_is_in_Validate_or_merged_Code_makes_its_Integration_branch_merging_the_branches_of_those_not_merged()
    {
        var inValidate = InValidate(Root(4), Gated);
        var merged = MergedRoot(3);
        var root = Root(5, inValidate, merged);
        Planned(root, Gated);

        var heard = root.Blocks.Hear(AsBlockers(inValidate, merged), false, Gated, Now);

        Assert.Equal(["sofa/WEB-4"], Assert.IsType<MakeItsBranch>(Assert.Single(heard)).Merging);
        Assert.Equal(WorkItemState.AwaitsIntegrationBranch, root.State);
    }

    [Fact]
    public void Its_Integration_branch_made_cleanly_starts_Implement_on_it()
    {
        var blocker = InValidate(Root(4), Gated);
        var root = Root(5, blocker);
        Planned(root, Gated);
        root.Blocks.Hear(AsBlockers(blocker), false, Gated, Now);

        var made = root.Blocks.HearItsBranchMade([], Gated, Now);

        Assert.Equal(new EnterPhase(PhaseName.Implement), made[0]);
        Assert.Equal(PhaseName.Implement, Assert.IsType<StartRunOf>(made[1]).Phase);
        Assert.Equal((WorkItemState.Running, PhaseName.Implement), (root.State, root.Phase));
    }

    [Fact]
    public void A_plan_of_several_children_splits_once_its_Integration_branch_is_made()
    {
        var blocker = InValidate(Root(4), Gated);
        var root = Root(5, blocker);
        Planned(root, Gated, [SettingsPage, ThemeSwitch]);
        root.Blocks.Hear(AsBlockers(blocker), false, Gated, Now);

        var made = root.Blocks.HearItsBranchMade([], Gated, Now);

        Assert.Equal([new SplitInto(2)], made);
        Assert.Equal((WorkItemState.AwaitsChildren, "sofa/WEB-5"), (root.State, root.IntegrationBranch));
    }

    [Fact]
    public void A_conflict_making_its_Integration_branch_starts_the_Integrator_and_Implement_follows_once_it_has_integrated()
    {
        var blocker = InValidate(Root(4), Gated);
        var root = Root(5, blocker);
        Planned(root, Gated);
        root.Blocks.Hear(AsBlockers(blocker), false, Gated, Now);

        var made = root.Blocks.HearItsBranchMade(["sofa/WEB-4"], Gated, Now);
        var integrated = root.HearRunEnded(Finishing(root, "integrated"), Gated, Now);

        Assert.Equal(new EnterPhase(PhaseName.Integrate), made[0]);
        Assert.Equal(PhaseName.Integrate, Assert.IsType<StartRunOf>(made[1]).Phase);
        Assert.Equal(new EnterPhase(PhaseName.Implement), integrated[0]);
        Assert.Equal((WorkItemState.Running, PhaseName.Implement), (root.State, root.Phase));
    }

    [Fact]
    public void Removing_a_Block_has_a_root_waiting_for_its_blockers_check_them_again_and_with_none_left_it_goes_on_from_the_main_branch()
    {
        var blocker = InImplementOnTheSmallTrack(Root(4), Gated);
        var root = Root(5, blocker);
        Planned(root, Gated);

        var removing = root.Blocks.Remove(blocker);
        var heard = root.Blocks.Hear([], false, Gated, Now);

        Assert.Null(removing.Refusal);
        Assert.Equal([new CheckTheBlockers()], removing.Steps);
        Assert.Empty(root.BlockedByRequests);
        Assert.Equal(new EnterPhase(PhaseName.Implement), heard[0]);
        Assert.Equal("WEB-4 doesn't block WEB-5.", root.Blocks.Remove(blocker).Refusal);
    }

    [Fact]
    public void An_Autonomous_blocked_root_waits_Blocked_in_Validate_until_every_Request_blocking_it_has_merged_and_then_queues_its_merge()
    {
        var blocker = InValidate(Root(4), Gated);
        var root = BuiltOn(Autonomous, blocker);

        var showcased = Showcase(root, Autonomous);
        var whileItsBlockerWaits = root.Blocks.Hear(AsBlockers(blocker), false, Autonomous, Now);
        blocker.Merge.HearPullRequest(Merged, Now);
        var onceItMerged = root.Blocks.Hear(AsBlockers(blocker), false, Autonomous, Now);

        Assert.Equal([new EnterPhase(PhaseName.Validate), new CheckTheBlockers()], showcased.SkipWhile(s => s is not EnterPhase { Phase: PhaseName.Validate }));
        Assert.Empty(whileItsBlockerWaits);
        Assert.Equal([new QueueToMerge(IntoMain, Head)], onceItMerged);
        Assert.Equal((WorkItemState.QueuedToMerge, PhaseName.Validate), (root.State, root.Phase));
    }

    [Fact]
    public void A_Gated_blocked_roots_Accept_waits_for_every_Request_blocking_it_to_merge_and_can_be_withdrawn_meanwhile()
    {
        var blocker = InValidate(Root(4), Gated);
        var root = BuiltOn(Gated, blocker);
        Showcase(root, Gated);

        var accepted = root.Validate.AcceptAt(Head, Bo, Later);
        var waiting = root.Waiting;
        var withdrawn = root.Validate.Withdraw(Bo, Gated, Later);

        Assert.Null(accepted.Refusal);
        Assert.Contains(new CheckTheBlockers(), accepted.Steps);
        Assert.DoesNotContain(accepted.Steps, s => s is QueueToMerge);
        Assert.Equal(WaitKind.AcceptedToMerge, waiting!.Kind);
        Assert.Equal("Accepted at aaaaaaa: Sofa merges it into the main branch once every Request blocking it has merged. The Accept can be withdrawn until its merge starts.",
            waiting.Why);
        Assert.Null(withdrawn.Refusal);
        Assert.DoesNotContain(withdrawn.Steps, s => s is Unqueue);
        Assert.Equal((WorkItemState.AwaitsValidation, WaitKind.Validation), (root.State, root.WaitingFor));
    }

    [Fact]
    public void An_accepted_blocked_root_queues_its_merge_at_the_head_accepted_once_every_Request_blocking_it_has_merged()
    {
        var blocker = InValidate(Root(4), Gated);
        var root = BuiltOn(Gated, blocker);
        Showcase(root, Gated);
        root.Validate.AcceptAt(Head, Bo, Later);
        blocker.Merge.HearPullRequest(Merged, Now);

        var heard = root.Blocks.Hear(AsBlockers(blocker), false, Gated, Later);

        Assert.Equal([new QueueToMerge(IntoMain, Head)], heard);
        Assert.Equal((WorkItemState.QueuedToMerge, WaitKind.AcceptedToMerge), (root.State, root.WaitingFor));
    }

    [Fact]
    public void A_blocking_Requests_branch_moving_under_a_blocked_root_waiting_in_Validate_starts_its_Integrator()
    {
        var blocker = InValidate(Root(4), Gated);
        var root = BuiltOn(Gated, blocker);
        Showcase(root, Gated);
        var validateWait = root.WaitId!.Value;

        var moved = root.Blocks.Hear(AsBlockers(blocker), true, Gated, Later);

        Assert.Contains(new FlowStep.StopAwaiting(validateWait), moved);
        Assert.Contains(new EnterPhase(PhaseName.Integrate), moved);
        Assert.Equal((WorkItemState.Running, PhaseName.Integrate), (root.State, root.Phase));
    }

    [Fact]
    public void A_blocking_Requests_branch_moving_while_the_blocked_roots_Runs_are_under_way_starts_its_Integrator_once_its_work_is_done()
    {
        var blocker = InValidate(Root(4), Gated);
        var root = BuiltOn(Gated, blocker);

        var moved = root.Blocks.Hear(AsBlockers(blocker), true, Gated, Now);
        root.Merge.HearPullRequest(IntoMain, Now);
        root.Showcase.HearHead(Head, Gated, Now);
        var reviewed = Reviewed(root, Gated);
        var integrated = root.HearRunEnded(Finishing(root, "integrated"), Gated, Now);

        Assert.Empty(moved);
        Assert.Contains(new EnterPhase(PhaseName.Integrate), reviewed);
        Assert.DoesNotContain(new EnterPhase(PhaseName.Showcase), reviewed);
        Assert.Contains(new EnterPhase(PhaseName.Showcase), integrated);
    }

    [Fact]
    public void A_blocking_Requests_branch_moving_before_the_blocked_roots_work_began_changes_nothing()
    {
        var blocker = InImplementOnTheSmallTrack(Root(4), Gated);
        var root = Root(5, blocker);
        Planned(root, Gated);

        Assert.Empty(root.Blocks.Hear(AsBlockers(blocker), true, Gated, Now));
        Assert.Equal(WorkItemState.Blocked, root.State);
    }
}
