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

    public required DateTimeOffset OpenedAt { get; init; }

    public WorkItemState State { get; private set; } = WorkItemState.AwaitsDelegation;

    public PhaseName? Phase { get; private set; }

    public Track? Track { get; private set; }

    public bool TrackChosenByAUser { get; private set; }

    public PatternStep? Step { get; private set; }

    public int RunEndsHeard { get; private set; }

    public Guid? WaitId { get; private set; }

    public WaitKind? WaitingFor { get; private set; }

    public string? WaitingBecause { get; private set; }

    public DateTimeOffset? WaitingSince { get; private set; }

    public string? PullRequestRepository { get; private set; }

    public long? PullRequestNumber { get; private set; }

    public string? PullRequestUrl { get; private set; }

    public PullRequestState? PullRequestState { get; private set; }

    public bool PullRequestIntoDefaultBranch { get; private set; }

    public DateTimeOffset? DoneAt { get; private set; }

    public uint Version { get; private set; }

    public List<WorkItemRun> Runs { get; init; } = [];

    public List<PhaseEnd> PhaseEnds { get; init; } = [];

    public RequestRef Request => new(RequestRepository, RequestNumber, RequestUrl);

    public WaitDetails? Waiting =>
        WaitId is { } waitId
            ? new WaitDetails(waitId, WaitingFor!.Value, WaitingBecause!, WaitingSince!.Value, MayGoOnWithout(waitId))
            : null;

    public IReadOnlyList<WorkItemRun> RunsUnderWay => [.. OfTheStep.Where(r => r.IsUnderWay)];

    public WorkItemPullRequest? PullRequest =>
        PullRequestUrl is { } url ? new WorkItemPullRequest(PullRequestRepository!, PullRequestNumber!.Value, url, PullRequestState!.Value, PullRequestIntoDefaultBranch)
            : null;

    public static string KeyOf(string projectKey, int number) => $"{projectKey}-{number}";

    public IReadOnlyList<FlowStep> Begin(FlowOfAProject flow, DateTimeOffset now) =>
        State == WorkItemState.AwaitsDelegation && Phase is null && DelegatingUserId is not null && flow.First is { } first
            ? Enter(first, flow, now)
            : [];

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
            run.NeedsAUserBecause = $"Its {phase} Run asked: {question.Text}";
        }
        else if (ended.State == RunState.Finished && PhaseOutcomes.Named(phase, ended.Outcome) is { } outcome)
        {
            run.Outcome = outcome.Name;
        }
        else
        {
            run.NeedsAUserBecause = $"Its {phase} Run ended {ended.State}{(ended.Why is { Length: > 0 } why ? $": {why}" : ".")}";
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
        if (run.Step != PatternStep.Panel)
        {
            return UsersDecision.Refused($"{Key} goes on without a Run only of a Panel; Retry its {run.Phase} Run instead.");
        }

        if (!MayGoOnWithout(runId))
        {
            return UsersDecision.Refused($"{Key} goes on without a Run of its Panel only while at least two of the Panel's Runs finished.");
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

    public UsersDecision Approve(PhaseName phase, Guid byUserId, DateTimeOffset now, FlowOfAProject flow)
    {
        if (AwaitingApproval(phase) is { } end)
        {
            end.Decide(PhaseEndStanding.Approved, byUserId, null, now);
            return UsersDecision.Taken([.. StopAwaiting(), .. GoOnFrom(phase, flow, now)]);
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
        var stepThatWroteIt = Runs.SingleOrDefault(r => r.RunId == end.RunId)?.Step ?? PatternStep.Solo;
        return UsersDecision.Taken([.. StopAwaiting(), .. StartStep(phase, stepThatWroteIt, [flow.PhaseOf(phase).Cast], now)]);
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

    public IReadOnlyList<FlowStep> HearWhetherItMerges(WorkItemPullRequest pullRequest, bool merges, DateTimeOffset now)
    {
        var conflictAwaited = State == WorkItemState.AwaitsUser && WaitingFor == WaitKind.PullRequestConflicting;
        if (!merges && State == WorkItemState.AwaitsPullRequest)
        {
            State = WorkItemState.AwaitsUser;
            return [Await(Guid.CreateVersion7(), WaitKind.PullRequestConflicting,
                $"Its pull request {pullRequest.Url} conflicts with the main branch.", pullRequest.Url, now)];
        }

        return merges && conflictAwaited ? [.. StopAwaiting(), .. AwaitThePullRequest()] : [];
    }

    public UsersDecision Resolve(Guid byUserId, FlowOfAProject flow, DateTimeOffset now)
    {
        if (State != WorkItemState.AwaitsUser || WaitingFor != WaitKind.PullRequestConflicting || PullRequestUrl is not { } url)
        {
            return UsersDecision.Refused($"{Key}'s pull request has no conflict to resolve.");
        }

        return UsersDecision.Taken([
            .. StopAwaiting(),
            .. StartStep(PhaseName.Implement, PatternStep.Solo, [flow.PhaseOf(PhaseName.Implement).Cast], now, resolvingConflictOf: url),
        ]);
    }

    public IReadOnlyList<FlowStep> HearPullRequest(WorkItemPullRequest pullRequest, DateTimeOffset now)
    {
        if (State == WorkItemState.Done)
        {
            return [];
        }

        PullRequestRepository = pullRequest.Repository;
        PullRequestNumber = pullRequest.Number;
        PullRequestUrl = pullRequest.Url;
        PullRequestState = pullRequest.State;
        PullRequestIntoDefaultBranch = pullRequest.IntoDefaultBranch;
        var closedBefore = State == WorkItemState.AwaitsUser && WaitingFor == WaitKind.PullRequestClosedUnmerged;
        return pullRequest.State switch
        {
            Contracts.Code.PullRequestState.Open when closedBefore => [.. StopAwaiting(), .. AwaitThePullRequest()],
            Contracts.Code.PullRequestState.Merged when pullRequest.IntoDefaultBranch && Phase == PhaseName.Implement && State != WorkItemState.Running =>
                Finish(pullRequest, now),
            Contracts.Code.PullRequestState.ClosedUnmerged when State == WorkItemState.AwaitsPullRequest => ClosedUnmerged(pullRequest, now),
            _ => [],
        };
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

    private IEnumerable<WorkItemRun> OfTheStep => Runs.Where(r => r.InStep).OrderBy(r => r.PlaceInStep).ThenBy(r => r.StartedAt);

    private bool MayGoOnWithout(Guid runId) =>
        WaitingFor == WaitKind.RunGoneWrong
        && Runs.SingleOrDefault(r => r.RunId == runId) is { Step: PatternStep.Panel, InStep: true }
        && OfTheStep.Count(r => r.Outcome is not null) >= FlowOfAProject.FinishedRunsAPanelGoesOnWith;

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

        if (Step == PatternStep.Panel)
        {
            return StartStep(phase, PatternStep.Synthesis, [flow.PhaseOf(phase).Cast], now);
        }

        var finished = ofTheStep.Single(r => r.Outcome is not null);
        return Finished(phase, finished.Outcome!, finished.RunId, flow, now);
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
            InStep = true,
            StartedAt = now,
        };
        Runs.Add(again);
        return [new StartRunOf(again.Phase, again.RunId, again.AgentId.Value, again.Step)];
    }

    private PhaseEnd? AwaitingApproval(PhaseName phase) =>
        State == WorkItemState.AwaitsApproval && Phase == phase
            ? PhaseEnds.LastOrDefault(e => e.Phase == phase && e.Standing == PhaseEndStanding.AwaitsApproval)
            : null;

    private List<FlowStep> Finished(PhaseName phase, string outcome, Guid runId, FlowOfAProject flow, DateTimeOffset now)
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
        };
        PhaseEnds.Add(end);

        List<FlowStep> steps = FlowOfAProject.Reports(phase) ? [new ReportPhase(phase, runId)] : [];
        if (gate == Gate.Approve)
        {
            State = WorkItemState.AwaitsApproval;
            steps.Add(Await(runId, WaitKind.Approval, $"Its {phase} waits for a User's approval.", RequestUrl, now));
            return steps;
        }

        steps.AddRange(GoOnFrom(phase, flow, now));
        return steps;
    }

    private List<FlowStep> GoOnFrom(PhaseName phase, FlowOfAProject flow, DateTimeOffset now)
    {
        if (flow.After(phase, Track) is { } next)
        {
            return Enter(next, flow, now);
        }

        return PullRequest switch
        {
            { State: Contracts.Code.PullRequestState.Merged, IntoDefaultBranch: true } merged => Finish(merged, now),
            { State: Contracts.Code.PullRequestState.ClosedUnmerged } closed => ClosedUnmerged(closed, now),
            _ => AwaitThePullRequest(),
        };
    }

    private List<FlowStep> AwaitThePullRequest()
    {
        State = WorkItemState.AwaitsPullRequest;
        return [];
    }

    private List<FlowStep> ClosedUnmerged(WorkItemPullRequest pullRequest, DateTimeOffset now)
    {
        State = WorkItemState.AwaitsUser;
        return [Await(Guid.CreateVersion7(), WaitKind.PullRequestClosedUnmerged,
            $"Its pull request {pullRequest.Url} was closed without being merged.", pullRequest.Url, now)];
    }

    private List<FlowStep> Finish(WorkItemPullRequest pullRequest, DateTimeOffset now)
    {
        var steps = StopAwaiting();
        State = WorkItemState.Done;
        DoneAt = now;
        steps.Add(new ReachMainBranch());
        steps.Add(new ReportMerged(pullRequest));
        return steps;
    }

    private List<FlowStep> Enter(PhaseName phase, FlowOfAProject flow, DateTimeOffset now)
    {
        var entering = flow.PhaseOf(phase);
        return
        [
            new EnterPhase(phase),
            .. flow.RunsAPanel(phase, Track)
                ? StartStep(phase, PatternStep.Panel, entering.PanelCast, now)
                : StartStep(phase, PatternStep.Solo, [entering.Cast], now),
        ];
    }

    private List<FlowStep> StartStep(
        PhaseName phase, PatternStep step, IReadOnlyList<Guid> cast, DateTimeOffset now, string? resolvingConflictOf = null)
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
                RunId = runId, WorkItemId = Id, Phase = phase, AgentId = agentId, Step = step, PlaceInStep = place, InStep = true, StartedAt = now,
            });
            starts.Add(new StartRunOf(phase, runId, agentId, step, resolvingConflictOf));
        }

        return starts;
    }

    private AwaitUser Await(Guid waitId, WaitKind kind, string why, string url, DateTimeOffset now)
    {
        WaitId = waitId;
        WaitingFor = kind;
        WaitingBecause = WorkItemRules.WhyOf(why);
        WaitingSince = now;
        return new AwaitUser(waitId, kind, WaitingBecause, url);
    }

    private List<FlowStep> StopAwaiting()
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
