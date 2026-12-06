using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.Flow.WorkItems;

public sealed class WorkItem
{
    public required Guid Id { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required Guid ProjectId { get; init; }

    public required int Number { get; init; }

    public required string Key { get; init; }

    public required string Title { get; init; }

    public required Guid RequestId { get; init; }

    public required string RequestRepository { get; init; }

    public required long RequestNumber { get; init; }

    public required string RequestUrl { get; init; }

    public Guid? DelegatingUserId { get; set; }

    public Guid? ParentId { get; init; }

    public int? PlaceInPlan { get; init; }

    public string? Covers { get; init; }

    public List<string> AcceptanceCriteria { get; init; } = [];

    public List<Guid> BlockedBy { get; init; } = [];

    public List<Guid> BlockedByRequests { get; init; } = [];

    public Guid? Corrects { get; init; }

    public Guid? FollowsUp { get; init; }

    public int? FollowsUpFinding { get; init; }

    public bool FollowedUpMerged { get; internal set; }

    public bool BlockersMovedUnder { get; internal set; }

    public required DateTimeOffset OpenedAt { get; init; }

    public WorkItemState State { get; internal set; } = WorkItemState.AwaitsDelegation;

    public PhaseName? Phase { get; internal set; }

    public Track? Track { get; internal set; }

    public bool TrackChosenByAUser { get; internal set; }

    public PatternStep? Step { get; internal set; }

    public int RunEndsHeard { get; private set; }

    public int FixRounds { get; internal set; }

    public int FixRoundsGranted { get; internal set; }

    public Guid? WaitId { get; private set; }

    public WaitKind? WaitingFor { get; private set; }

    public string? WaitingBecause { get; private set; }

    public DateTimeOffset? WaitingSince { get; private set; }

    public string? PullRequestRepository { get; internal set; }

    public long? PullRequestNumber { get; internal set; }

    public string? PullRequestUrl { get; internal set; }

    public PullRequestState? PullRequestState { get; internal set; }

    public bool PullRequestIntoDefaultBranch { get; internal set; }

    public string? PullRequestBaseBranch { get; internal set; }

    public string? IntegrationBranch { get; internal set; }

    public PreviewState? PreviewState { get; private set; }

    public string? PreviewCommit { get; private set; }

    public string? PreviewAddress { get; private set; }

    public string? PreviewDescription { get; private set; }

    public string? PreviewLogUrl { get; private set; }

    public string? Head { get; internal set; }

    public string? ShowcasingCommit { get; internal set; }

    public string? ShowcasingAddress { get; internal set; }

    public DateTimeOffset? AwaitingPreviewSince { get; internal set; }

    public ValidationMode? ValidationModeChosen { get; set; }

    public string? ValidatingHead { get; internal set; }

    public string? AcceptedHead { get; internal set; }

    public Guid? AcceptedByUserId { get; internal set; }

    public string? AcceptedByGitHubLogin { get; internal set; }

    public DateTimeOffset? AcceptedAt { get; internal set; }

    public string? AcceptedWith { get; internal set; }

    public DateTimeOffset? MergeStartedAt { get; internal set; }

    public ValidationStanding? Validation { get; internal set; }

    public DateTimeOffset? DoneAt { get; internal set; }

    public uint Version { get; private set; }

    public List<WorkItemRun> Runs { get; init; } = [];

    public List<PhaseEnd> PhaseEnds { get; init; } = [];

    public List<Finding> Findings { get; init; } = [];

    public RequestRef Request => new(RequestRepository, RequestNumber, RequestUrl);

    public WaitDetails? Waiting =>
        WaitId is { } waitId
            ? new WaitDetails(waitId, WaitingFor!.Value, WaitingBecause!, WaitingSince!.Value, MayGoOnWithout(waitId))
            : null;

    public IReadOnlyList<WorkItemRun> RunsUnderWay => [.. OfTheStep.Where(r => r.IsUnderWay)];

    public WorkItemPullRequest? PullRequest =>
        PullRequestUrl is { } url ? new WorkItemPullRequest(PullRequestRepository!, PullRequestNumber!.Value, url, PullRequestState!.Value, PullRequestIntoDefaultBranch,
            PullRequestBaseBranch ?? "")
            : null;

    public WorkItemPreview? Preview =>
        PreviewState is { } state ? new WorkItemPreview(state, PreviewCommit!, PreviewAddress, PreviewDescription, PreviewLogUrl) : null;

    public bool HearPreview(WorkItemPreview preview)
    {
        if (IsAChild || Preview == preview)
        {
            return false;
        }

        PreviewState = preview.State;
        PreviewCommit = preview.Commit;
        PreviewAddress = preview.State == Contracts.Flow.PreviewState.Ready ? preview.Address : null;
        PreviewDescription = preview.Description;
        PreviewLogUrl = preview.LogUrl;
        return true;
    }

    public static string KeyOf(string projectKey, int number) => $"{projectKey}-{number}";

    public bool IsAChild => ParentId is not null;

    public bool IsAFollowUp => FollowsUp is not null;

    public bool MergesIntoAnIntegrationBranch => IsAChild && IntegrationBranch is not null;

    public WorkItemSplit Split => new(this);

    public WorkItemReview Review => new(this);

    public WorkItemDiscussion Discussion => new(this);

    public WorkItemMerge Merge => new(this);

    public WorkItemShowcase Showcase => new(this);

    public WorkItemValidate Validate => new(this);

    public WorkItemBlocks Blocks => new(this);

    public WorkItemFollowUp FollowUp => new(this);

    public IReadOnlyList<FlowStep> Begin(FlowOfAProject flow, DateTimeOffset now)
    {
        var waitingToBegin = MergesIntoAnIntegrationBranch ? WorkItemState.AwaitsIntegrationBranch : WorkItemState.AwaitsDelegation;
        if (State != waitingToBegin || Phase is not null || DelegatingUserId is null)
        {
            return [];
        }

        if (IsAFollowUp)
        {
            return FollowUp.Begin(flow, now);
        }

        if (!IsAChild)
        {
            return flow.First is { } first ? Enter(first, flow, now) : [];
        }

        if (BlockedBy.Count > 0)
        {
            State = WorkItemState.Blocked;
            return [];
        }

        return Split.BeginItsPart(flow, now);
    }

    public IReadOnlyList<FlowStep> HearRunEnded(RunEnded ended, FlowOfAProject flow, DateTimeOffset now)
    {
        var steps = new List<FlowStep>();
        if (Runs.SingleOrDefault(r => r.RunId == ended.RunId && r.IsUnderWay) is not { } run)
        {
            if (ended.RetryOf is not { } retryOf || !IsAUsersRetryOfARunGoneWrong(retryOf, ended.Phase))
            {
                return [];
            }

            steps.AddRange(FollowAUsersRetry(retryOf, ended.RunId, now));
            run = Runs.Single(r => r.RunId == ended.RunId);
        }

        RunEndsHeard++;
        var phase = Phase!.Value;
        run.EndedAs = EndedAs(ended);
        run.EndedAt = now;
        if (ended.State is RunState.Failed or RunState.Lost && ended.RetriedBy is { } retry)
        {
            FollowRetry(run.RunId, retry, now);
            return steps;
        }

        if (ended is { State: RunState.Finished, Question: { } question })
        {
            run.AskedQuestionId = question.QuestionId;
            run.NeedsAUserBecause = WorkItemRules.WhyOf($"Its {phase} Run asked: {question.Text}");
        }
        else if (ended.State == RunState.Finished && PhaseOutcomes.Named(phase, run.Step, ended.Outcome) is { } outcome)
        {
            run.Outcome = outcome.Name;
            run.Children = ended.Children is { Count: > 0 } children ? [.. children] : null;
            Review.KeepTheFindingsOf(run, ended, now);
            Showcase.KeepTheGuideOf(run, ended);
        }
        else
        {
            run.NeedsAUserBecause = WorkItemRules.WhyOf($"Its {phase} Run ended {ended.State}{(ended.Why is { Length: > 0 } why ? $": {why}" : ".")}");
        }

        if (RunsUnderWay.Count > 0)
        {
            return steps;
        }

        steps.AddRange(StepEnded(flow, now));
        return steps;
    }

    public IReadOnlyList<FlowStep> HearRetriedByAUser(RunRetriedByAUser retried, DateTimeOffset now) =>
        IsAUsersRetryOfARunGoneWrong(retried.RetryOf, retried.Phase) && Runs.All(r => r.RunId != retried.RunId)
            ? FollowAUsersRetry(retried.RetryOf, retried.RunId, now)
            : [];

    public UsersDecision GoOnWithout(Guid runId, FlowOfAProject flow, DateTimeOffset now)
    {
        if (State != WorkItemState.AwaitsUser || WaitingFor != WaitKind.RunGoneWrong || WaitId != runId)
        {
            return UsersDecision.Refused($"{Key} waits on no such Run gone wrong.");
        }

        var run = Runs.Single(r => r.RunId == runId);
        if (!IsOneOfMany(run.Step))
        {
            return UsersDecision.Refused($"{Key} goes on without a Run only of a Panel or of a Discussion's comments; Retry its {run.Phase} Run instead.");
        }

        if (!MayGoOnWithout(runId))
        {
            return UsersDecision.Refused(FlowOfAProject.FinishedRunsToGoOnWith(run.Phase, Track) == 1
                ? $"{Key} goes on without a Run of its Panel only while at least one of the Panel's Runs finished."
                : $"{Key} goes on without a Run of its Panel only while at least two of the Panel's Runs finished.");
        }

        run.GoneOnWithout = true;
        return UsersDecision.Taken([.. StopAwaiting(), .. StepEnded(flow, now)]);
    }

    public UsersDecision ChangeTrack(Track track)
    {
        if (State == WorkItemState.Done)
        {
            return UsersDecision.Refused($"{Key} is done; its Track no longer changes anything.");
        }

        Track = track;
        TrackChosenByAUser = true;
        return UsersDecision.Taken([]);
    }

    public UsersDecision Approve(PhaseName phase, Guid byUserId, DateTimeOffset now, FlowOfAProject flow, IReadOnlyList<Guid>? heldBack = null)
    {
        if (AwaitingApproval(phase) is { } end)
        {
            end.Decide(PhaseEndStanding.Approved, byUserId, null, now);
            return UsersDecision.Taken([
                .. StopAwaiting(),
                .. LeavingThePlansGate(end, PlanGateOutcome.Approved, byUserId, heldBack ?? []),
                .. GoOnFrom(phase, flow, now),
            ]);
        }

        if (PhaseEnds.LastOrDefault(e => e.Phase == phase) is { Standing: PhaseEndStanding.Unverified } unverified)
        {
            unverified.Decide(PhaseEndStanding.Verified, byUserId, null, now);
            return UsersDecision.Taken([]);
        }

        return UsersDecision.Refused($"{Key} has no {phase} waiting for a User's approval.");
    }

    public UsersDecision SendBack(PhaseName phase, Guid byUserId, string comment, FlowOfAProject flow, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(comment))
        {
            return UsersDecision.Refused("Sending a Phase back takes a comment saying what to change.");
        }

        if (AwaitingApproval(phase) is not { } end)
        {
            return UsersDecision.Refused($"{Key} has no {phase} waiting for a User's approval.");
        }

        end.Decide(PhaseEndStanding.SentBack, byUserId, comment.Trim(), now);
        var runThatWroteIt = Runs.SingleOrDefault(r => r.RunId == end.RunId);
        return UsersDecision.Taken([
            .. StopAwaiting(),
            .. LeavingThePlansGate(end, PlanGateOutcome.SentBack, byUserId, []),
            .. StartStep(phase, runThatWroteIt?.Step ?? PatternStep.Solo, [flow.PhaseOf(phase).Cast], now, runThatWroteIt?.Round ?? 0),
        ]);
    }

    public IReadOnlyList<FlowStep> HearQuestionAnswered(Guid questionId, FlowOfAProject flow, DateTimeOffset now)
    {
        if (OfTheStep.FirstOrDefault(r => r.AskedQuestionId == questionId && !r.QuestionAnswered) is not { } asking)
        {
            return [];
        }

        asking.QuestionAnswered = true;
        return State == WorkItemState.AwaitsAnswer && WaitId == questionId
            ? [.. StopAwaiting(), .. StepEnded(flow, now)]
            : [];
    }

    private bool IsAUsersRetryOfARunGoneWrong(Guid retryOf, PhaseName phase) =>
        State is WorkItemState.AwaitsUser or WorkItemState.Running
        && phase == Phase
        && OfTheStep.Any(r => r.RunId == retryOf && r.HasGoneWrong && !r.GoneOnWithout);

    private List<FlowStep> FollowAUsersRetry(Guid retryOf, Guid retryId, DateTimeOffset now)
    {
        FollowRetry(retryOf, retryId, now);
        if (WaitingFor != WaitKind.RunGoneWrong || WaitId != retryOf)
        {
            return [];
        }

        State = WorkItemState.Running;
        return StopAwaiting();
    }

    internal IEnumerable<WorkItemRun> OfTheStep => Runs.Where(r => r.InStep).OrderBy(r => r.PlaceInStep).ThenBy(r => r.StartedAt);

    private bool MayGoOnWithout(Guid runId) =>
        WaitingFor == WaitKind.RunGoneWrong
        && Runs.SingleOrDefault(r => r.RunId == runId) is { InStep: true } run
        && IsOneOfMany(run.Step)
        && OfTheStep.Count(r => r.Outcome is not null) >= FlowOfAProject.FinishedRunsToGoOnWith(run.Phase, Track);

    private static bool IsOneOfMany(PatternStep step) => step is PatternStep.Panel or PatternStep.Comment;

    private WorkItemRun FollowRetry(Guid retryOf, Guid retryId, DateTimeOffset now)
    {
        var retried = Runs.Single(r => r.RunId == retryOf);
        retried.InStep = false;
        var retry = new WorkItemRun
        {
            RunId = retryId,
            WorkItemId = Id,
            Phase = retried.Phase,
            AgentId = retried.AgentId,
            Step = retried.Step,
            PlaceInStep = retried.PlaceInStep,
            Round = retried.Round,
            InStep = true,
            StartedAt = now,
            RetryOf = retryOf,
        };
        Runs.Add(retry);
        return retry;
    }

    private List<FlowStep> StepEnded(FlowOfAProject flow, DateTimeOffset now)
    {
        var phase = Phase!.Value;
        var ofTheStep = OfTheStep.ToList();
        if (ofTheStep.Any(r => r.IsUnderWay))
        {
            State = WorkItemState.Running;
            return [];
        }

        if (ofTheStep.FirstOrDefault(r => r.HasGoneWrong && !r.GoneOnWithout) is { } goneWrong)
        {
            State = WorkItemState.AwaitsUser;
            return [Await(goneWrong.RunId, WaitKind.RunGoneWrong, goneWrong.NeedsAUserBecause!, RequestUrl, now)];
        }

        var asking = ofTheStep.Where(r => r.AskedQuestionId is not null).ToList();
        if (asking.Where(r => r.QuestionAnswered).ToList() is { Count: > 0 } answered)
        {
            State = WorkItemState.Running;
            return [.. answered.SelectMany(r => AskAgain(r, flow, now))];
        }

        if (asking.FirstOrDefault() is { } unanswered)
        {
            State = WorkItemState.AwaitsAnswer;
            return [Await(unanswered.AskedQuestionId!.Value, WaitKind.Question, unanswered.NeedsAUserBecause!, RequestUrl, now)];
        }

        var finished = ofTheStep.Where(r => r.Outcome is not null).ToList();
        var round = ofTheStep[0].Round;
        return Step switch
        {
            PatternStep.Panel when flow.ReviewsAndTriages(phase) => Review.ReviewersEnded(phase, round, flow, now),
            PatternStep.Triage => Review.Triaged(finished.Single(), flow, now),
            PatternStep.Panel => StartStep(phase, PatternStep.Synthesis, [flow.PhaseOf(phase).Cast], now),
            PatternStep.Synthesis when Discussion.Discusses(phase, flow) => Discussion.StartComments(phase, round + 1, now),
            PatternStep.Comment when finished.All(r => r.Outcome == PhaseOutcomes.Agrees.Name) =>
                Finished(phase, PhaseOutcomes.Planned.Name, Discussion.PlanUnderDiscussion(phase).RunId, flow, now),
            PatternStep.Comment => StartStep(phase, PatternStep.Revision, [flow.PhaseOf(phase).Cast], now, round),
            PatternStep.Revision when finished.Single().Outcome == PhaseOutcomes.Revised.Name && Discussion.Discusses(phase, flow) =>
                round < flow.PhaseOf(phase).DiscussionRounds
                    ? Discussion.StartComments(phase, round + 1, now)
                    : Finished(phase, PhaseOutcomes.Planned.Name, finished.Single().RunId, flow, now, Discussion.ObjectionsOpenIn(phase, round)),
            PatternStep.Revision => Finished(phase, PhaseOutcomes.Planned.Name, finished.Single().RunId, flow, now),
            _ => Finished(phase, finished.Single().Outcome!, finished.Single().RunId, flow, now),
        };
    }

    private List<FlowStep> AskAgain(WorkItemRun asked, FlowOfAProject flow, DateTimeOffset now)
    {
        asked.InStep = false;
        var again = new WorkItemRun
        {
            RunId = Guid.CreateVersion7(),
            WorkItemId = Id,
            Phase = asked.Phase,
            AgentId = asked.AgentId ?? flow.PhaseOf(asked.Phase).Cast,
            Step = asked.Step,
            PlaceInStep = asked.PlaceInStep,
            Round = asked.Round,
            InStep = true,
            StartedAt = now,
        };
        Runs.Add(again);
        return [new StartRunOf(again.Phase, again.RunId, again.AgentId.Value, again.Step, again.Round)];
    }

    private PhaseEnd? AwaitingApproval(PhaseName phase) =>
        State == WorkItemState.AwaitsApproval && Phase == phase
            ? PhaseEnds.LastOrDefault(e => e.Phase == phase && e.Standing == PhaseEndStanding.AwaitsApproval)
            : null;

    internal List<FlowStep> Finished(
        PhaseName phase, string outcome, Guid runId, FlowOfAProject flow, DateTimeOffset now, int? objectionsOpenOnRunningOutOfRounds = null)
    {
        if (phase == PhaseName.Triage && !TrackChosenByAUser)
        {
            Track = FlowOfAProject.TrackOf(outcome);
        }

        var gate = flow.GateOf(phase, Track);
        var end = new PhaseEnd
        {
            RunId = runId,
            WorkItemId = Id,
            Phase = phase,
            Outcome = outcome,
            Gate = gate,
            Standing = gate switch
            {
                Gate.Approve => PhaseEndStanding.AwaitsApproval,
                Gate.ReviewAfterwards => PhaseEndStanding.Unverified,
                _ => PhaseEndStanding.WentOn,
            },
            EndedAt = now,
            RanOutOfRounds = objectionsOpenOnRunningOutOfRounds is not null,
        };
        PhaseEnds.Add(end);

        List<FlowStep> steps = FlowOfAProject.Reports(phase) && !Review.IsAFixRound(runId) && !IsAChild ? [new ReportPhase(phase, runId)] : [];
        if (gate == Gate.Approve)
        {
            State = WorkItemState.AwaitsApproval;
            steps.Add(Await(runId, WaitKind.Approval, WhyItWaitsForApproval(phase, objectionsOpenOnRunningOutOfRounds), RequestUrl, now));
            return steps;
        }

        steps.AddRange(LeavingThePlansGate(end, PlanGateOutcome.WentOn, null, []));
        steps.AddRange(GoOnFrom(phase, flow, now));
        return steps;
    }

    private static IEnumerable<FlowStep> LeavingThePlansGate(PhaseEnd end, PlanGateOutcome outcome, Guid? byUserId, IReadOnlyList<Guid> heldBack) =>
        end.Phase == PhaseName.Plan ? [new LeaveThePlansGate(end.RunId, outcome, byUserId, heldBack)] : [];

    private static string WhyItWaitsForApproval(PhaseName phase, int? objectionsOpenOnRunningOutOfRounds) =>
        objectionsOpenOnRunningOutOfRounds switch
        {
            null => $"Its {phase} waits for a User's approval.",
            1 => $"Its {phase} waits for a User's approval, its Discussion having run out of rounds with 1 objection open.",
            var open => $"Its {phase} waits for a User's approval, its Discussion having run out of rounds with {open} objections open.",
        };

    internal List<FlowStep> GoOnFrom(PhaseName phase, FlowOfAProject flow, DateTimeOffset now)
    {
        if (phase == PhaseName.Plan && Blocks.WaitForItsBlockers)
        {
            return Blocks.AwaitThem();
        }

        if (phase == PhaseName.Plan && FollowUp.WaitsForWhatItFollowsUp)
        {
            return FollowUp.AwaitWhatItFollowsUp();
        }

        if (phase == PhaseName.Integrate && !IsAChild && !Blocks.ItsWorkBegan)
        {
            return GoOnPastThePlan(flow, now);
        }

        return GoOnPast(phase, flow, now);
    }

    internal List<FlowStep> GoOnPastThePlan(FlowOfAProject flow, DateTimeOffset now) => GoOnPast(PhaseName.Plan, flow, now);

    private List<FlowStep> GoOnPast(PhaseName phase, FlowOfAProject flow, DateTimeOffset now)
    {
        if (phase is PhaseName.Implement or PhaseName.Review && PullRequest is { } mergedBeforeItsReview && Merge.MergedWhereItGoes(mergedBeforeItsReview))
        {
            return Merge.Finish(mergedBeforeItsReview, now);
        }

        if (phase == PhaseName.Plan && PlannedChildren.Split(Split.ChildrenOfThePlan))
        {
            State = WorkItemState.AwaitsChildren;
            IntegrationBranch = IntegrationBranches.Of(Key);
            return [new SplitInto(Split.ChildrenOfThePlan.Count)];
        }

        if (flow.After(phase, Track) is { } next)
        {
            return Enter(next, flow, now);
        }

        if (!IsAChild && Blocks.IntegrateOnceItsWorkIsDone(flow))
        {
            return Enter(PhaseName.Integrate, flow, now);
        }

        if (Showcase.ComesAfter(phase, flow))
        {
            return Showcase.Enter(flow, now);
        }

        if (Validate.ComesAfter(phase, flow) && PullRequest is { State: Contracts.Code.PullRequestState.Open, IntoDefaultBranch: true } toValidate)
        {
            return Validate.Enter(toValidate, flow, now);
        }

        return PullRequest switch
        {
            { } merged when Merge.MergedWhereItGoes(merged) => Merge.Finish(merged, now),
            { State: Contracts.Code.PullRequestState.ClosedUnmerged } closed => Merge.ClosedUnmerged(closed, now),
            { State: Contracts.Code.PullRequestState.Open } open => Merge.AwaitOrQueue(open, now),
            _ => Merge.AwaitThePullRequest(),
        };
    }

    internal List<FlowStep> Enter(PhaseName phase, FlowOfAProject flow, DateTimeOffset now)
    {
        var entering = flow.PhaseOf(phase);
        return
        [
            new EnterPhase(phase),
            .. flow.RunsAPanel(phase, Track)
                ? StartStep(phase, PatternStep.Panel, entering.PanelCast, now, flow.ReviewsAndTriages(phase) ? Review.NextReviewRound : 0)
                : StartStep(phase, PatternStep.Solo, [entering.Cast], now),
        ];
    }

    internal List<FlowStep> StartStep(
        PhaseName phase, PatternStep step, IReadOnlyList<Guid> cast, DateTimeOffset now, int round = 0, string? resolvingConflictOf = null)
    {
        foreach (var earlier in Runs.Where(r => r.InStep))
        {
            earlier.InStep = false;
        }

        Phase = phase;
        Step = step;
        State = WorkItemState.Running;
        var starts = new List<FlowStep>();
        foreach (var (agentId, place) in cast.Select((agentId, place) => (agentId, place)))
        {
            var runId = Guid.CreateVersion7();
            Runs.Add(new WorkItemRun
            {
                RunId = runId, WorkItemId = Id, Phase = phase, AgentId = agentId, Step = step, PlaceInStep = place, Round = round, InStep = true,
                StartedAt = now,
            });
            starts.Add(new StartRunOf(phase, runId, agentId, step, round, resolvingConflictOf));
        }

        return starts;
    }

    internal AwaitUser Await(Guid waitId, WaitKind kind, string why, string url, DateTimeOffset now)
    {
        WaitId = waitId;
        WaitingFor = kind;
        WaitingBecause = WorkItemRules.WhyOf(why);
        WaitingSince = now;
        return new AwaitUser(waitId, kind, WaitingBecause, url);
    }

    internal List<FlowStep> StopAwaiting()
    {
        if (WaitId is not { } waitId)
        {
            return [];
        }

        WaitId = null;
        WaitingFor = null;
        WaitingBecause = null;
        WaitingSince = null;
        return [new FlowStep.StopAwaiting(waitId)];
    }

    private static string EndedAs(RunEnded ended) => ended switch
    {
        { State: RunState.Finished, Question: not null } => "Finished, asking a Question",
        { State: RunState.Finished, Outcome: { } outcome } => $"Finished: {outcome}",
        _ => ended.State.ToString(),
    };
}
