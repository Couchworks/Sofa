using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class ReviewFlowTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Ada = Guid.NewGuid();
    private static readonly Guid Triager = Guid.NewGuid();
    private static readonly Guid Lead = Guid.NewGuid();
    private static readonly Guid Builder = Guid.NewGuid();
    private static readonly Guid CorrectnessReviewer = Guid.NewGuid();
    private static readonly Guid StandardsReviewer = Guid.NewGuid();

    private static readonly FlowOfAProject WithAReview = new(
    [
        new PhaseInFlow(PhaseName.Triage, 0, Gate.Auto, Triager),
        new PhaseInFlow(PhaseName.Spec, 1, Gate.Approve, Lead),
        new PhaseInFlow(PhaseName.Plan, 2, Gate.Approve, Lead),
        new PhaseInFlow(PhaseName.Implement, 3, Gate.Auto, Builder),
        new PhaseInFlow(PhaseName.Review, 4, Gate.Auto, Lead, Pattern.ReviewAndTriage, [CorrectnessReviewer, StandardsReviewer]),
    ]);

    private static readonly FlowOfAProject WithoutAReview = new(
    [
        new PhaseInFlow(PhaseName.Triage, 0, Gate.Auto, Triager),
        new PhaseInFlow(PhaseName.Spec, 1, Gate.Approve, Lead),
        new PhaseInFlow(PhaseName.Plan, 2, Gate.Approve, Lead),
        new PhaseInFlow(PhaseName.Implement, 3, Gate.Auto, Builder),
    ]);

    private static readonly WorkItemPullRequest OpenPullRequest =
        new("acme/demo", 7, "https://github.com/acme/demo/pull/7", PullRequestState.Open, IntoDefaultBranch: true);

    private static readonly RaisedFinding NullCheck =
        new("The filter forgets a null tag", "A list item without a tag throws.", Blocking: true, "src/list.ts", 12, 18);

    private static readonly RaisedFinding Rename = new("Rename the helper", "`doIt` says nothing.", Blocking: false);

    private static readonly RaisedFinding TestsStyle = new("Tests not in the Project's style", "They use `it` where the Project uses `test`.", Blocking: false);

    private static WorkItem Opened() => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        Number = 1,
        Key = "DEMO-1",
        Title = "Add a sortable list",
        RequestId = Guid.NewGuid(),
        RequestRepository = "acme/demo",
        RequestNumber = 12,
        RequestUrl = "https://github.com/acme/demo/issues/12",
        DelegatingUserId = Ada,
        OpenedAt = Now,
    };

    private static Guid UnderWay(WorkItem workItem) => workItem.RunsUnderWay.Single().RunId;

    private static Guid RunOf(WorkItem workItem, Guid agentId) => workItem.RunsUnderWay.Single(r => r.AgentId == agentId).RunId;

    private static RunEnded Finishing(WorkItem workItem, Guid runId, string outcome,
        IReadOnlyList<RaisedFinding>? findings = null, IReadOnlyList<SettlementOfAFinding>? settlements = null) =>
        new(runId, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, RunState.Finished, null, null, null, outcome, null,
            Findings: findings, Settlements: settlements);

    private static IReadOnlyList<FlowStep> Implementing(WorkItem workItem, FlowOfAProject flow) =>
        workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem), "implemented"), flow, Now);

    private static IReadOnlyList<FlowStep> Reviewing(WorkItem workItem, Guid reviewer, params RaisedFinding[] findings) =>
        workItem.HearRunEnded(Finishing(workItem, RunOf(workItem, reviewer), "reviewed", findings), WithAReview, Now);

    private static IReadOnlyList<FlowStep> Triaging(WorkItem workItem, FlowOfAProject flow, params (int Finding, string As)[] settlements) =>
        workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem), "settled",
            settlements: [.. settlements.Select(s => new SettlementOfAFinding(s.Finding, s.As, $"Settled {s.As}, for its reasons."))]), flow, Now);

    private static WorkItem InReview(Track track = Track.Small, FlowOfAProject? flow = null)
    {
        flow ??= WithAReview;
        var workItem = Opened();
        workItem.Begin(flow, Now);
        workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem), track == Track.Small ? "small" : "full"), flow, Now);
        if (track == Track.Full)
        {
            workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem), "specified"), flow, Now);
            workItem.Approve(PhaseName.Spec, Ada, Now, flow);
            workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem), "planned"), flow, Now);
            workItem.Approve(PhaseName.Plan, Ada, Now, flow);
        }
        else
        {
            workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem), "planned"), flow, Now);
        }

        Implementing(workItem, flow);
        return workItem;
    }

    private static WorkItem Triaged(params (int Finding, string As)[] settlements)
    {
        var workItem = InReview();
        Reviewing(workItem, CorrectnessReviewer, NullCheck, Rename);
        Reviewing(workItem, StandardsReviewer, TestsStyle);
        Triaging(workItem, WithAReview, settlements);
        return workItem;
    }

    private static WorkItem OutOfFixRounds()
    {
        var workItem = InReview();
        for (var round = 1; round <= 3; round++)
        {
            Reviewing(workItem, CorrectnessReviewer, NullCheck);
            Reviewing(workItem, StandardsReviewer);
            Triaging(workItem, WithAReview, (workItem.Findings.Max(f => f.Number), Settlements.Fix));
            if (round < 3)
            {
                Implementing(workItem, WithAReview);
            }
        }

        return workItem;
    }

    [Fact]
    public void Implement_finishing_enters_Review_and_starts_its_Reviewers_together_in_its_first_round()
    {
        var workItem = InReview();

        var reviewers = workItem.RunsUnderWay;

        Assert.Equal((WorkItemState.Running, PhaseName.Review, PatternStep.Panel), (workItem.State, workItem.Phase, workItem.Step));
        Assert.Equal([CorrectnessReviewer, StandardsReviewer], reviewers.Select(r => r.AgentId!.Value));
        Assert.All(reviewers, r => Assert.Equal(1, r.Round));
        Assert.Equal(PhaseEndStanding.WentOn, workItem.PhaseEnds.Single(e => e.Phase == PhaseName.Implement).Standing);
    }

    [Fact]
    public void A_Project_with_no_Review_Phase_waits_for_its_pull_request_after_Implement_as_before()
    {
        var workItem = InReview(flow: WithoutAReview);

        Assert.Equal((WorkItemState.AwaitsPullRequest, PhaseName.Implement), (workItem.State, workItem.Phase));
        Assert.Empty(workItem.RunsUnderWay);
    }

    [Fact]
    public void The_Reviewers_Findings_are_numbered_on_the_Work_Item_as_they_come_with_their_Reviewer_and_place()
    {
        var workItem = InReview();
        var correctness = RunOf(workItem, CorrectnessReviewer);
        var standards = RunOf(workItem, StandardsReviewer);

        var whileOneReviews = Reviewing(workItem, StandardsReviewer, TestsStyle);
        Reviewing(workItem, CorrectnessReviewer, NullCheck, Rename);

        Assert.Empty(whileOneReviews);
        Assert.Equal([(1, standards, TestsStyle.Title), (2, correctness, NullCheck.Title), (3, correctness, Rename.Title)],
            workItem.Findings.Select(f => (f.Number, f.RaisedByRunId, f.Title)));
        var nullCheck = workItem.Findings.Single(f => f.Number == 2);
        Assert.Equal((1, CorrectnessReviewer, true, "src/list.ts", 12, 18),
            (nullCheck.Round, nullCheck.ReviewerId!.Value, nullCheck.Blocking, nullCheck.File, nullCheck.FromLine!.Value, nullCheck.ToLine!.Value));
        Assert.All(workItem.Findings, f => Assert.Null(f.SettledAs));
    }

    [Fact]
    public void Once_every_Reviewer_has_ended_the_Lead_triages_the_rounds_Findings()
    {
        var workItem = InReview();
        Reviewing(workItem, CorrectnessReviewer, NullCheck);

        var steps = Reviewing(workItem, StandardsReviewer);

        var triage = Assert.Single(workItem.RunsUnderWay);
        Assert.Equal([new StartRunOf(PhaseName.Review, triage.RunId, Lead, PatternStep.Triage, 1)], steps);
        Assert.Equal(PatternStep.Triage, workItem.Step);
    }

    [Fact]
    public void A_round_in_which_no_Reviewer_raises_a_Finding_needs_no_triage_and_waits_for_the_pull_request()
    {
        var workItem = InReview();
        Reviewing(workItem, CorrectnessReviewer);

        var steps = Reviewing(workItem, StandardsReviewer);

        Assert.Empty(steps);
        Assert.Equal((WorkItemState.AwaitsPullRequest, PhaseName.Review), (workItem.State, workItem.Phase));
        var end = workItem.PhaseEnds.Single(e => e.Phase == PhaseName.Review);
        Assert.Equal((PhaseOutcomes.Reviewed.Name, PhaseEndStanding.WentOn), (end.Outcome, end.Standing));
        Assert.DoesNotContain(workItem.Runs, r => r.Step == PatternStep.Triage);
    }

    [Fact]
    public void A_triage_settles_each_Finding_with_its_reason_and_files_each_follow_up()
    {
        var workItem = InReview();
        Reviewing(workItem, CorrectnessReviewer, NullCheck, Rename);
        Reviewing(workItem, StandardsReviewer, TestsStyle);
        var triage = UnderWay(workItem);

        var steps = Triaging(workItem, WithAReview, (1, Settlements.Fix), (2, Settlements.FollowUp), (3, Settlements.Dismiss));

        Assert.Equal([Settlement.Fix, Settlement.FollowUp, Settlement.Dismiss], workItem.Findings.Select(f => f.SettledAs!.Value));
        Assert.All(workItem.Findings, f => Assert.Equal((triage, Now), (f.SettledByRunId!.Value, f.SettledAt!.Value)));
        Assert.Equal("Settled dismiss, for its reasons.", workItem.Findings.Single(f => f.Number == 3).Reason);
        Assert.Equal(new FileAFollowUp(2), Assert.Single(steps.OfType<FileAFollowUp>()));
    }

    [Fact]
    public void A_fix_sends_the_Work_Item_back_to_Implement_in_its_first_fix_round_on_its_branch()
    {
        var workItem = InReview();
        Reviewing(workItem, CorrectnessReviewer, NullCheck, Rename);
        Reviewing(workItem, StandardsReviewer, TestsStyle);

        var steps = Triaging(workItem, WithAReview, (1, Settlements.Fix), (2, Settlements.FollowUp), (3, Settlements.Fix));

        var fixing = Assert.Single(workItem.RunsUnderWay);
        Assert.Equal([new FileAFollowUp(2), new EnterPhase(PhaseName.Implement), new StartRunOf(PhaseName.Implement, fixing.RunId, Builder, PatternStep.Solo, 1)],
            steps);
        Assert.Equal((WorkItemState.Running, PhaseName.Implement, 1), (workItem.State, workItem.Phase, workItem.FixRounds));
        Assert.Equal([1, null, 1], workItem.Findings.Select(f => f.FixRound));
    }

    [Fact]
    public void After_a_fix_round_the_next_Review_runs_the_whole_Panel_again_and_coming_back_clean_waits_for_the_pull_request()
    {
        var workItem = Triaged((1, Settlements.Fix), (2, Settlements.Dismiss), (3, Settlements.Dismiss));

        var reviewingAgain = Implementing(workItem, WithAReview);
        var secondRound = workItem.RunsUnderWay;
        Reviewing(workItem, CorrectnessReviewer);
        Reviewing(workItem, StandardsReviewer);

        Assert.Equal(new EnterPhase(PhaseName.Review), reviewingAgain[0]);
        Assert.DoesNotContain(reviewingAgain, s => s is ReportPhase);
        Assert.Equal([CorrectnessReviewer, StandardsReviewer], secondRound.Select(r => r.AgentId!.Value));
        Assert.All(secondRound, r => Assert.Equal((PatternStep.Panel, 2), (r.Step, r.Round)));
        Assert.Equal(WorkItemState.AwaitsPullRequest, workItem.State);
        Assert.Equal(2, workItem.PhaseEnds.Count(e => e.Phase == PhaseName.Implement));
    }

    [Fact]
    public void A_triage_settling_no_fix_waits_for_the_pull_request()
    {
        var workItem = Triaged((1, Settlements.Dismiss), (2, Settlements.FollowUp), (3, Settlements.Dismiss));

        Assert.Equal((WorkItemState.AwaitsPullRequest, 0), (workItem.State, workItem.FixRounds));
        Assert.Equal(PhaseOutcomes.Reviewed.Name, workItem.PhaseEnds.Single(e => e.Phase == PhaseName.Review).Outcome);
    }

    [Fact]
    public void Past_the_fix_round_limit_the_Work_Item_waits_for_its_User_and_reports_its_Review()
    {
        var workItem = InReview();
        IReadOnlyList<FlowStep> steps = [];
        for (var round = 1; round <= 3; round++)
        {
            Reviewing(workItem, CorrectnessReviewer, NullCheck);
            Reviewing(workItem, StandardsReviewer);
            steps = Triaging(workItem, WithAReview, (round, Settlements.Fix));
            if (round < 3)
            {
                Implementing(workItem, WithAReview);
            }
        }

        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.FixRoundsRunOut, 2), (workItem.State, workItem.WaitingFor, workItem.FixRounds));
        Assert.Equal("Its Review left 1 fix open after 2 fix rounds, its limit: give it one more round, or leave it as is as a follow-up.",
            workItem.WaitingBecause);
        Assert.Contains(new ReportReview(), steps);
        Assert.Contains(steps, s => s is AwaitUser { Kind: WaitKind.FixRoundsRunOut });
        Assert.Null(workItem.Findings.Single(f => f.Number == 3).FixRound);
    }

    [Fact]
    public void A_Review_allowed_no_fix_rounds_waits_for_its_User_at_its_first_fix()
    {
        var noFixRounds = new FlowOfAProject(
        [
            .. WithAReview.Phases.Where(p => p.Name != PhaseName.Review),
            WithAReview.PhaseOf(PhaseName.Review) with { FixRounds = 0 },
        ]);
        var workItem = InReview(flow: noFixRounds);
        Reviewing(workItem, CorrectnessReviewer, NullCheck);
        Reviewing(workItem, StandardsReviewer);

        Triaging(workItem, noFixRounds, (1, Settlements.Fix));

        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.FixRoundsRunOut, 0), (workItem.State, workItem.WaitingFor, workItem.FixRounds));
        Assert.DoesNotContain(workItem.RunsUnderWay, r => r.Phase == PhaseName.Implement);
    }

    [Fact]
    public void A_Review_allowed_one_fix_round_says_so_when_it_runs_out()
    {
        var oneFixRound = new FlowOfAProject(
        [
            .. WithAReview.Phases.Where(p => p.Name != PhaseName.Review),
            WithAReview.PhaseOf(PhaseName.Review) with { FixRounds = 1 },
        ]);
        var workItem = InReview(flow: oneFixRound);
        for (var round = 1; round <= 2; round++)
        {
            Reviewing(workItem, CorrectnessReviewer, NullCheck);
            Reviewing(workItem, StandardsReviewer);
            Triaging(workItem, oneFixRound, (round, Settlements.Fix));
            if (round < 2)
            {
                Implementing(workItem, oneFixRound);
            }
        }

        Assert.Equal("Its Review left 1 fix open after 1 fix round, its limit: give it one more round, or leave it as is as a follow-up.",
            workItem.WaitingBecause);
    }

    [Fact]
    public void One_more_round_sends_the_open_fixes_back_to_Implement()
    {
        var workItem = OutOfFixRounds();
        var waitId = workItem.WaitId!.Value;

        var decision = workItem.Review.GrantOneMoreFixRound(Ada, WithAReview, Now);

        var fixing = Assert.Single(workItem.RunsUnderWay);
        Assert.Null(decision.Refusal);
        Assert.Equal([new FlowStep.StopAwaiting(waitId), new EnterPhase(PhaseName.Implement), new StartRunOf(PhaseName.Implement, fixing.RunId, Builder, PatternStep.Solo, 3)],
            decision.Steps);
        Assert.Equal(3, workItem.Findings.Single(f => f.Number == 3).FixRound);
    }

    [Fact]
    public void After_one_more_round_a_Review_still_raising_a_fix_waits_for_the_User_again()
    {
        var workItem = OutOfFixRounds();
        workItem.Review.GrantOneMoreFixRound(Ada, WithAReview, Now);
        Implementing(workItem, WithAReview);
        Reviewing(workItem, CorrectnessReviewer, NullCheck);
        Reviewing(workItem, StandardsReviewer);

        Triaging(workItem, WithAReview, (4, Settlements.Fix));

        Assert.Equal((WorkItemState.AwaitsUser, WaitKind.FixRoundsRunOut, 3), (workItem.State, workItem.WaitingFor, workItem.FixRounds));
    }

    [Fact]
    public void Leave_as_is_turns_the_open_fixes_into_follow_ups_filed_and_waits_for_the_pull_request()
    {
        var workItem = OutOfFixRounds();
        var waitId = workItem.WaitId!.Value;

        var decision = workItem.Review.LeaveFixesAsIs(Ada, WithAReview, Now);

        Assert.Null(decision.Refusal);
        Assert.Equal([new FlowStep.StopAwaiting(waitId), new FileAFollowUp(3)], decision.Steps);
        Assert.Equal(WorkItemState.AwaitsPullRequest, workItem.State);
        var leftAsIs = workItem.Findings.Single(f => f.Number == 3);
        Assert.Equal((Settlement.FollowUp, Ada), (leftAsIs.SettledAs!.Value, leftAsIs.SettledByUserId!.Value));
        Assert.StartsWith("Left as is by a User after 2 fix rounds.", leftAsIs.Reason);
        Assert.Equal(Settlement.Fix, workItem.Findings.Single(f => f.Number == 1).SettledAs);
    }

    [Fact]
    public void One_more_round_and_leaving_as_is_are_refused_unless_the_fix_rounds_ran_out()
    {
        var workItem = InReview();

        Assert.Equal("DEMO-1 has no fixes left open past its fix round limit.", workItem.Review.GrantOneMoreFixRound(Ada, WithAReview, Now).Refusal);
        Assert.Equal("DEMO-1 has no fixes left open past its fix round limit.", workItem.Review.LeaveFixesAsIs(Ada, WithAReview, Now).Refusal);
    }

    [Fact]
    public void A_follow_up_filed_is_kept_on_its_Finding_and_reports_the_Review_once()
    {
        var workItem = Triaged((1, Settlements.Dismiss), (2, Settlements.FollowUp), (3, Settlements.Dismiss));

        var filed = workItem.Review.HearFollowUpFiled(2, "https://github.com/acme/demo/issues/40");
        var heardAgain = workItem.Review.HearFollowUpFiled(2, "https://github.com/acme/demo/issues/40");

        Assert.Equal([new ReportReview()], filed);
        Assert.Empty(heardAgain);
        Assert.Equal("https://github.com/acme/demo/issues/40", workItem.Findings.Single(f => f.Number == 2).FollowUpUrl);
        Assert.Empty(workItem.Review.HearFollowUpFiled(1, "https://github.com/acme/demo/issues/41"));
    }

    [Fact]
    public void A_pull_request_merged_while_the_Reviewers_run_finishes_the_Work_Item_once_triaged_rather_than_fixing()
    {
        var workItem = InReview();
        workItem.Merge.HearPullRequest(OpenPullRequest, Now);
        Reviewing(workItem, CorrectnessReviewer, NullCheck);
        Reviewing(workItem, StandardsReviewer);
        workItem.Merge.HearPullRequest(OpenPullRequest with { State = PullRequestState.Merged }, Now);

        var steps = Triaging(workItem, WithAReview, (1, Settlements.Fix));

        Assert.Equal(WorkItemState.Done, workItem.State);
        Assert.Contains(new ReachMainBranch(), steps);
    }

    [Fact]
    public void A_pull_request_merged_while_a_fix_round_runs_finishes_the_Work_Item_without_another_Review()
    {
        var workItem = Triaged((1, Settlements.Fix), (2, Settlements.Dismiss), (3, Settlements.Dismiss));
        workItem.Merge.HearPullRequest(OpenPullRequest with { State = PullRequestState.Merged }, Now);

        var steps = Implementing(workItem, WithAReview);

        Assert.Equal(WorkItemState.Done, workItem.State);
        Assert.DoesNotContain(steps, s => s is EnterPhase);
    }

    [Fact]
    public void A_pull_request_merged_while_the_fix_rounds_ran_out_finishes_the_Work_Item()
    {
        var workItem = OutOfFixRounds();

        var steps = workItem.Merge.HearPullRequest(OpenPullRequest with { State = PullRequestState.Merged }, Now);

        Assert.Equal(WorkItemState.Done, workItem.State);
        Assert.Contains(steps, s => s is FlowStep.StopAwaiting);
    }

    [Fact]
    public void On_the_Small_Track_a_Reviewers_Run_gone_wrong_may_be_gone_on_without_once_one_Reviewer_finished()
    {
        var workItem = InReview(Track.Small);
        Reviewing(workItem, CorrectnessReviewer, NullCheck);
        var standards = RunOf(workItem, StandardsReviewer);
        workItem.HearRunEnded(new RunEnded(standards, workItem.WorkspaceId, workItem.Id, PhaseName.Review, RunState.Failed, "It crashed.",
            null, null, null, null), WithAReview, Now);

        var waiting = workItem.Waiting!;
        var decision = workItem.GoOnWithout(standards, WithAReview, Now);

        Assert.True(waiting.MayGoOnWithoutIt);
        Assert.Null(decision.Refusal);
        Assert.Equal(PatternStep.Triage, workItem.Step);
    }

    [Fact]
    public void On_the_Full_Track_a_Reviewers_Run_gone_wrong_is_gone_on_without_only_while_two_Reviewers_finished()
    {
        var workItem = InReview(Track.Full);
        Reviewing(workItem, CorrectnessReviewer, NullCheck);
        var standards = RunOf(workItem, StandardsReviewer);
        workItem.HearRunEnded(new RunEnded(standards, workItem.WorkspaceId, workItem.Id, PhaseName.Review, RunState.Failed, "It crashed.",
            null, null, null, null), WithAReview, Now);

        Assert.False(workItem.Waiting!.MayGoOnWithoutIt);
        Assert.NotNull(workItem.GoOnWithout(standards, WithAReview, Now).Refusal);
    }

    [Fact]
    public void The_triage_is_never_gone_on_without()
    {
        var workItem = InReview();
        Reviewing(workItem, CorrectnessReviewer, NullCheck);
        Reviewing(workItem, StandardsReviewer);
        var triage = UnderWay(workItem);
        workItem.HearRunEnded(new RunEnded(triage, workItem.WorkspaceId, workItem.Id, PhaseName.Review, RunState.Failed, "It crashed.",
            null, null, null, null), WithAReview, Now);

        Assert.False(workItem.Waiting!.MayGoOnWithoutIt);
        Assert.NotNull(workItem.GoOnWithout(triage, WithAReview, Now).Refusal);
    }
}
