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

    public required DateTimeOffset OpenedAt { get; init; }

    public WorkItemState State { get; private set; } = WorkItemState.AwaitsDelegation;

    public PhaseName? Phase { get; private set; }

    public Track? Track { get; private set; }

    public bool TrackChosenByAUser { get; private set; }

    public PatternStep? Step { get; private set; }

    public int RunEndsHeard { get; private set; }

    public int FixRounds { get; private set; }

    public int FixRoundsGranted { get; private set; }

    public Guid? WaitId { get; private set; }

    public WaitKind? WaitingFor { get; private set; }

    public string? WaitingBecause { get; private set; }

    public DateTimeOffset? WaitingSince { get; private set; }

    public string? PullRequestRepository { get; private set; }

    public long? PullRequestNumber { get; private set; }

    public string? PullRequestUrl { get; private set; }

    public PullRequestState? PullRequestState { get; private set; }

    public bool PullRequestIntoDefaultBranch { get; private set; }

    public string? PullRequestBaseBranch { get; private set; }

    public string? IntegrationBranch { get; private set; }

    public DateTimeOffset? DoneAt { get; private set; }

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

    public const int MostIntegrationsInARow = 3;

    public static string KeyOf(string projectKey, int number) => $"{projectKey}-{number}";

    public bool IsAChild => ParentId is not null;

    public bool MergesIntoAnIntegrationBranch => IsAChild && IntegrationBranch is not null;

    private bool OpensFromItsIntegrationBranch => !IsAChild && IntegrationBranch is not null && State != WorkItemState.AwaitsChildren;

    public IReadOnlyList<Guid> RunsItsChildrenRead =>
        [.. new[] { PhaseName.Spec, PhaseName.Plan }.Select(phase => PhaseEnds.LastOrDefault(e => e.Phase == phase)?.RunId).OfType<Guid>()];

    public IReadOnlyList<PlannedChild> ChildrenOfThePlan =>
        PhaseEnds.LastOrDefault(e => e.Phase == PhaseName.Plan) is { } planned
            ? Runs.SingleOrDefault(r => r.RunId == planned.RunId)?.Children ?? []
            : [];

    public IReadOnlyList<FlowStep> Begin(FlowOfAProject flow, DateTimeOffset now)
    {
        var waitingToBegin = MergesIntoAnIntegrationBranch ? WorkItemState.AwaitsIntegrationBranch : WorkItemState.AwaitsDelegation;
        if (State != waitingToBegin || Phase is not null || DelegatingUserId is null)
        {
            return [];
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

        return BeginItsPart(flow, now);
    }

    public IReadOnlyList<WorkItem> Children(int firstNumber, DateTimeOffset now)
    {
        var planned = ChildrenOfThePlan;
        var ids = planned.Select(_ => Guid.CreateVersion7()).ToList();
        var projectKey = Key[..Key.LastIndexOf('-')];
        return [.. planned.Select((child, at) => new WorkItem
        {
            Id = ids[at],
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            Number = firstNumber + at,
            Key = KeyOf(projectKey, firstNumber + at),
            Title = WorkItemRules.TitleOf(child.Title),
            RequestId = RequestId,
            RequestRepository = RequestRepository,
            RequestNumber = RequestNumber,
            RequestUrl = RequestUrl,
            DelegatingUserId = DelegatingUserId,
            OpenedAt = now,
            ParentId = Id,
            PlaceInPlan = at + 1,
            Covers = child.Covers,
            AcceptanceCriteria = [.. child.Criteria],
            BlockedBy = [.. child.Blockers.Select(place => ids[place - 1])],
            Track = Track,
            TrackChosenByAUser = TrackChosenByAUser,
            IntegrationBranch = IntegrationBranch,
            State = IntegrationBranch is null ? WorkItemState.AwaitsDelegation : WorkItemState.AwaitsIntegrationBranch,
        })];
    }

    public IReadOnlyList<FlowStep> HearSiblingsDone(IReadOnlyCollection<Guid> done, FlowOfAProject flow, DateTimeOffset now) =>
        State == WorkItemState.Blocked && BlockedBy.All(done.Contains) ? BeginItsPart(flow, now) : [];

    public IReadOnlyList<FlowStep> HearChildrenDone(int done, int children, FlowOfAProject flow, DateTimeOffset now)
    {
        if (State != WorkItemState.AwaitsChildren || done < children)
        {
            return [];
        }

        if (IntegrationBranch is not null && flow.Has(PhaseName.Integrate))
        {
            State = WorkItemState.AwaitsPullRequest;
            Phase = PhaseName.Integrate;
            Step = null;
            return [new EnterPhase(PhaseName.Integrate), new OpenRootPullRequest()];
        }

        if (IntegrationBranch is not null)
        {
            State = WorkItemState.AwaitsPullRequest;
            return [new OpenRootPullRequest()];
        }

        State = WorkItemState.Done;
        DoneAt = now;
        return [new ReachMainBranch()];
    }

    private List<FlowStep> BeginItsPart(FlowOfAProject flow, DateTimeOffset now) =>
        flow.After(PhaseName.Plan, Track) is { } first ? Enter(first, flow, now) : [];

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
        else if (ended.State == RunState.Finished && PhaseOutcomes.Named(phase, run.Step, ended.Outcome) is { } outcome)
        {
            run.Outcome = outcome.Name;
            run.Children = ended.Children is { Count: > 0 } children ? [.. children] : null;
            KeepTheFindingsOf(run, ended, now);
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
        var runThatWroteIt = Runs.SingleOrDefault(r => r.RunId == end.RunId);
        return UsersDecision.Taken([
            .. StopAwaiting(),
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

    public IReadOnlyList<FlowStep> HearWhetherItMerges(WorkItemPullRequest pullRequest, bool merges, DateTimeOffset now, FlowOfAProject? flow = null)
    {
        var conflictAwaited = State == WorkItemState.AwaitsUser && WaitingFor == WaitKind.PullRequestConflicting;
        if (!merges && State is WorkItemState.AwaitsPullRequest or WorkItemState.QueuedToMerge)
        {
            return ResolveTheConflict(pullRequest.Url, flow, now);
        }

        if (!merges || !conflictAwaited)
        {
            return [];
        }

        return MergesIntoAnIntegrationBranch && flow is not null
            ? [.. StopAwaiting(), .. Enter(PhaseName.Review, flow, now)]
            : [.. StopAwaiting(), .. AwaitThePullRequest()];
    }

    public IReadOnlyList<FlowStep> HearMergeRefused(MergeRefusal refusal, string why, FlowOfAProject flow, DateTimeOffset now)
    {
        if (State != WorkItemState.QueuedToMerge || PullRequestUrl is not { } url)
        {
            return [];
        }

        if (refusal == MergeRefusal.HeadMoved)
        {
            return Enter(PhaseName.Review, flow, now);
        }

        if (refusal == MergeRefusal.Conflicting)
        {
            return ResolveTheConflict(url, flow, now);
        }

        State = WorkItemState.AwaitsUser;
        return [Await(Guid.CreateVersion7(), WaitKind.MergeRefused,
            $"Sofa couldn't merge its pull request {url} into {IntegrationBranch}: {why.Trim()} Merge it there on GitHub to go on.", url, now)];
    }

    private List<FlowStep> ResolveTheConflict(string url, FlowOfAProject? flow, DateTimeOffset now)
    {
        if (flow is null || !flow.Has(PhaseName.Integrate) || !(MergesIntoAnIntegrationBranch || OpensFromItsIntegrationBranch))
        {
            return AwaitAConflictResolved(url, now);
        }

        return IntegrationsInARow < MostIntegrationsInARow
            ? Enter(PhaseName.Integrate, flow, now)
            : AwaitAConflictResolved(url, now, $" It still did after its Integrator resolved it {MostIntegrationsInARow} times in a row.");
    }

    private int IntegrationsInARow =>
        PhaseEnds.OrderBy(e => e.EndedAt).AsEnumerable().Reverse().TakeWhile(e => e.Phase == PhaseName.Integrate).Count();

    private List<FlowStep> AwaitAConflictResolved(string url, DateTimeOffset now, string afterIntegrating = "")
    {
        State = WorkItemState.AwaitsUser;
        var against = MergesIntoAnIntegrationBranch ? $"its Integration branch {IntegrationBranch}" : "the main branch";
        return [Await(Guid.CreateVersion7(), WaitKind.PullRequestConflicting, $"Its pull request {url} conflicts with {against}.{afterIntegrating}", url, now)];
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

        var heardBefore = PullRequestUrl is not null;
        PullRequestRepository = pullRequest.Repository;
        PullRequestNumber = pullRequest.Number;
        PullRequestUrl = pullRequest.Url;
        PullRequestState = pullRequest.State;
        PullRequestIntoDefaultBranch = pullRequest.IntoDefaultBranch;
        PullRequestBaseBranch = pullRequest.BaseBranch;
        var closedBefore = State == WorkItemState.AwaitsUser && WaitingFor == WaitKind.PullRequestClosedUnmerged;
        return pullRequest.State switch
        {
            Contracts.Code.PullRequestState.Open when closedBefore => [.. StopAwaiting(), .. AwaitOrQueue(pullRequest, now)],
            Contracts.Code.PullRequestState.Open when State == WorkItemState.AwaitsPullRequest && MergesIntoAnIntegrationBranch =>
                Queue(pullRequest, now),
            Contracts.Code.PullRequestState.Open when State == WorkItemState.AwaitsPullRequest && OpensFromItsIntegrationBranch && !heardBefore =>
                [new ReportRootPullRequest(pullRequest)],
            Contracts.Code.PullRequestState.Merged when MergedWhereItGoes(pullRequest)
                && (Phase is PhaseName.Implement or PhaseName.Review or PhaseName.Integrate || OpensFromItsIntegrationBranch)
                && State != WorkItemState.Running =>
                Finish(pullRequest, now),
            Contracts.Code.PullRequestState.ClosedUnmerged when State is WorkItemState.AwaitsPullRequest or WorkItemState.QueuedToMerge =>
                ClosedUnmerged(pullRequest, now),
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
            PatternStep.Panel when flow.ReviewsAndTriages(phase) => ReviewersEnded(phase, round, flow, now),
            PatternStep.Triage => Triaged(finished.Single(), flow, now),
            PatternStep.Panel => StartStep(phase, PatternStep.Synthesis, [flow.PhaseOf(phase).Cast], now),
            PatternStep.Synthesis when Discusses(phase, flow) => StartComments(phase, round + 1, now),
            PatternStep.Comment when finished.All(r => r.Outcome == PhaseOutcomes.Agrees.Name) =>
                Finished(phase, PhaseOutcomes.Planned.Name, PlanUnderDiscussion(phase).RunId, flow, now),
            PatternStep.Comment => StartStep(phase, PatternStep.Revision, [flow.PhaseOf(phase).Cast], now, round),
            PatternStep.Revision when finished.Single().Outcome == PhaseOutcomes.Revised.Name && Discusses(phase, flow) =>
                round < flow.PhaseOf(phase).DiscussionRounds
                    ? StartComments(phase, round + 1, now)
                    : Finished(phase, PhaseOutcomes.Planned.Name, finished.Single().RunId, flow, now, ObjectionsOpenIn(phase, round)),
            PatternStep.Revision => Finished(phase, PhaseOutcomes.Planned.Name, finished.Single().RunId, flow, now),
            _ => Finished(phase, finished.Single().Outcome!, finished.Single().RunId, flow, now),
        };
    }

    public UsersDecision GrantOneMoreFixRound(Guid byUserId, FlowOfAProject flow, DateTimeOffset now)
    {
        if (!FixRoundsRanOut)
        {
            return UsersDecision.Refused($"{Key} has no fixes left open past its fix round limit.");
        }

        FixRoundsGranted++;
        return UsersDecision.Taken([.. StopAwaiting(), .. StartAFixRound(flow, now)]);
    }

    public UsersDecision LeaveFixesAsIs(Guid byUserId, FlowOfAProject flow, DateTimeOffset now)
    {
        if (!FixRoundsRanOut)
        {
            return UsersDecision.Refused($"{Key} has no fixes left open past its fix round limit.");
        }

        var leftAsIs = Findings.Where(f => f.IsAFixStillOpen).OrderBy(f => f.Number).ToList();
        foreach (var finding in leftAsIs)
        {
            finding.LeaveAsIs(byUserId, FixRounds, now);
        }

        var lastTriage = Runs.Where(r => r is { Phase: PhaseName.Review, Step: PatternStep.Triage, Outcome: not null }).OrderBy(r => r.StartedAt).Last();
        return UsersDecision.Taken(
        [
            .. StopAwaiting(),
            .. leftAsIs.Select(f => new FileAFollowUp(f.Number)),
            .. Finished(PhaseName.Review, PhaseOutcomes.Reviewed.Name, lastTriage.RunId, flow, now),
        ]);
    }

    public IReadOnlyList<FlowStep> HearFollowUpFiled(int number, string url)
    {
        if (Findings.SingleOrDefault(f => f.Number == number && f.SettledAs == Settlement.FollowUp) is not { } followUp || followUp.FollowUpUrl == url)
        {
            return [];
        }

        followUp.FollowUpUrl = url;
        return [new ReportReview()];
    }

    private bool IsAFixRound(Guid runId) => Runs.SingleOrDefault(r => r.RunId == runId) is { Phase: PhaseName.Implement, Round: > 0 };

    private bool FixRoundsRanOut => State == WorkItemState.AwaitsUser && WaitingFor == WaitKind.FixRoundsRunOut;

    private int NextReviewRound => Runs.Where(r => r.Phase == PhaseName.Review).Select(r => r.Round).DefaultIfEmpty(0).Max() + 1;

    private void KeepTheFindingsOf(WorkItemRun run, RunEnded ended, DateTimeOffset now)
    {
        if (run.Phase != PhaseName.Review)
        {
            return;
        }

        if (run.Step is PatternStep.Panel or PatternStep.Solo)
        {
            foreach (var raised in ended.Findings ?? [])
            {
                Findings.Add(new Finding
                {
                    WorkItemId = Id,
                    Number = Findings.Select(f => f.Number).DefaultIfEmpty(0).Max() + 1,
                    Round = run.Round,
                    RaisedByRunId = run.RunId,
                    ReviewerId = run.AgentId,
                    Title = raised.Title.Trim(),
                    Detail = raised.Detail.Trim(),
                    Blocking = raised.Blocking,
                    File = string.IsNullOrWhiteSpace(raised.File) ? null : raised.File.Trim(),
                    FromLine = raised.FromLine,
                    ToLine = raised.ToLine ?? raised.FromLine,
                    RaisedAt = now,
                });
            }
        }

        if (run.Step == PatternStep.Triage)
        {
            foreach (var settlement in ended.Settlements ?? [])
            {
                if (Findings.SingleOrDefault(f => f.Number == settlement.Finding && f.Round == run.Round && f.SettledAs is null) is { } finding
                    && Settlements.Named(settlement.As) is { } settledAs)
                {
                    finding.SettleByTheTriage(settledAs, settlement.Reason, run.RunId, now);
                }
            }
        }
    }

    private List<FlowStep> ReviewersEnded(PhaseName phase, int round, FlowOfAProject flow, DateTimeOffset now) =>
        Findings.Any(f => f.Round == round && f.SettledAs is null)
            ? StartStep(phase, PatternStep.Triage, [flow.PhaseOf(phase).Cast], now, round)
            : Finished(phase, PhaseOutcomes.Reviewed.Name, OfTheStep.Last(r => r.Outcome is not null).RunId, flow, now);

    private List<FlowStep> Triaged(WorkItemRun triage, FlowOfAProject flow, DateTimeOffset now)
    {
        List<FlowStep> filing =
        [
            .. Findings.Where(f => f.SettledByRunId == triage.RunId && f.SettledAs == Settlement.FollowUp)
                .OrderBy(f => f.Number)
                .Select(f => new FileAFollowUp(f.Number)),
        ];
        var openFixes = Findings.Count(f => f.IsAFixStillOpen);
        if (openFixes == 0 || PullRequest is { } merged && MergedWhereItGoes(merged))
        {
            return [.. filing, .. Finished(triage.Phase, PhaseOutcomes.Reviewed.Name, triage.RunId, flow, now)];
        }

        if (FixRounds < flow.PhaseOf(triage.Phase).FixRounds + FixRoundsGranted)
        {
            return [.. filing, .. StartAFixRound(flow, now)];
        }

        State = WorkItemState.AwaitsUser;
        return
        [
            .. filing,
            new ReportReview(),
            Await(Guid.CreateVersion7(), WaitKind.FixRoundsRunOut, WhyTheFixRoundsRanOut(openFixes), PullRequestUrl ?? RequestUrl, now),
        ];
    }

    private List<FlowStep> StartAFixRound(FlowOfAProject flow, DateTimeOffset now)
    {
        FixRounds++;
        foreach (var fix in Findings.Where(f => f.IsAFixStillOpen))
        {
            fix.FixRound = FixRounds;
        }

        return
        [
            new EnterPhase(PhaseName.Implement),
            .. StartStep(PhaseName.Implement, PatternStep.Solo, [flow.PhaseOf(PhaseName.Implement).Cast], now, FixRounds),
        ];
    }

    private string WhyTheFixRoundsRanOut(int open) =>
        open == 1
            ? $"Its Review left 1 fix open after {FixRoundsSaid(FixRounds)}, its limit: give it one more round, or leave it as is as a follow-up."
            : $"Its Review left {open} fixes open after {FixRoundsSaid(FixRounds)}, its limit: give them one more round, or leave them as is as follow-ups.";

    public static string FixRoundsSaid(int rounds) => rounds == 1 ? "1 fix round" : $"{rounds} fix rounds";

    private bool Discusses(PhaseName phase, FlowOfAProject flow) =>
        flow.PhaseOf(phase).DiscussionRounds > 0
        && !PhaseEnds.Any(e => e.Phase == phase && e.Standing == PhaseEndStanding.SentBack);

    private List<FlowStep> StartComments(PhaseName phase, int round, DateTimeOffset now) =>
        StartStep(phase, PatternStep.Comment, PlannersWhoseRunsFinishedOnThePanelOf(phase), now, round);

    private List<Guid> PlannersWhoseRunsFinishedOnThePanelOf(PhaseName phase) =>
    [
        .. Runs.Where(r => r is { Step: PatternStep.Panel, AgentId: not null, Outcome: not null } && r.Phase == phase)
            .OrderBy(r => r.PlaceInStep)
            .Select(r => r.AgentId!.Value)
            .Distinct(),
    ];

    public WorkItemRun PlanUnderDiscussion(PhaseName phase) =>
        Runs.Where(r => r.Phase == phase && r.Step is PatternStep.Synthesis or PatternStep.Revision && r.Outcome is not null)
            .OrderBy(r => r.Round)
            .ThenBy(r => r.StartedAt)
            .Last();

    private int ObjectionsOpenIn(PhaseName phase, int round) =>
        Runs.Count(r => r.Phase == phase && r.Step == PatternStep.Comment && r.Round == round && r.Outcome == PhaseOutcomes.Objects.Name);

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

    private List<FlowStep> Finished(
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

        List<FlowStep> steps = FlowOfAProject.Reports(phase) && !IsAFixRound(runId) && !IsAChild ? [new ReportPhase(phase, runId)] : [];
        if (gate == Gate.Approve)
        {
            State = WorkItemState.AwaitsApproval;
            steps.Add(Await(runId, WaitKind.Approval, WhyItWaitsForApproval(phase, objectionsOpenOnRunningOutOfRounds), RequestUrl, now));
            return steps;
        }

        steps.AddRange(GoOnFrom(phase, flow, now));
        return steps;
    }

    private static string WhyItWaitsForApproval(PhaseName phase, int? objectionsOpenOnRunningOutOfRounds) =>
        objectionsOpenOnRunningOutOfRounds switch
        {
            null => $"Its {phase} waits for a User's approval.",
            1 => $"Its {phase} waits for a User's approval, its Discussion having run out of rounds with 1 objection open.",
            var open => $"Its {phase} waits for a User's approval, its Discussion having run out of rounds with {open} objections open.",
        };

    private List<FlowStep> GoOnFrom(PhaseName phase, FlowOfAProject flow, DateTimeOffset now)
    {
        if (phase is PhaseName.Implement or PhaseName.Review && PullRequest is { } mergedBeforeItsReview && MergedWhereItGoes(mergedBeforeItsReview))
        {
            return Finish(mergedBeforeItsReview, now);
        }

        if (phase == PhaseName.Plan && PlannedChildren.Split(ChildrenOfThePlan))
        {
            State = WorkItemState.AwaitsChildren;
            IntegrationBranch = IntegrationBranches.Of(Key);
            return [new SplitInto(ChildrenOfThePlan.Count)];
        }

        if (flow.After(phase, Track) is { } next)
        {
            return Enter(next, flow, now);
        }

        return PullRequest switch
        {
            { } merged when MergedWhereItGoes(merged) => Finish(merged, now),
            { State: Contracts.Code.PullRequestState.ClosedUnmerged } closed => ClosedUnmerged(closed, now),
            { State: Contracts.Code.PullRequestState.Open } open => AwaitOrQueue(open, now),
            _ => AwaitThePullRequest(),
        };
    }

    private bool MergedWhereItGoes(WorkItemPullRequest pullRequest) =>
        pullRequest.State == Contracts.Code.PullRequestState.Merged
        && (MergesIntoAnIntegrationBranch ? pullRequest.BaseBranch == IntegrationBranch : pullRequest.IntoDefaultBranch);

    private List<FlowStep> AwaitOrQueue(WorkItemPullRequest open, DateTimeOffset now) =>
        MergesIntoAnIntegrationBranch ? Queue(open, now) : AwaitThePullRequest();

    private List<FlowStep> Queue(WorkItemPullRequest open, DateTimeOffset now)
    {
        if (open.BaseBranch != IntegrationBranch)
        {
            State = WorkItemState.AwaitsUser;
            return [Await(Guid.CreateVersion7(), WaitKind.MergeRefused,
                $"Its pull request {open.Url} goes into {open.BaseBranch}, not its Integration branch {IntegrationBranch}, so Sofa won't merge it. "
                + $"Merge it into {IntegrationBranch} on GitHub to go on.", open.Url, now)];
        }

        State = WorkItemState.QueuedToMerge;
        return [new QueueToMerge(open)];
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
        if (IsAChild)
        {
            steps.Add(new ChildDone());
            return steps;
        }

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
                ? StartStep(phase, PatternStep.Panel, entering.PanelCast, now, flow.ReviewsAndTriages(phase) ? NextReviewRound : 0)
                : StartStep(phase, PatternStep.Solo, [entering.Cast], now),
        ];
    }

    private List<FlowStep> StartStep(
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
