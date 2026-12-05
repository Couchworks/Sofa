using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.Flow.WorkItems;

public sealed class WorkItemValidate(WorkItem workItem)
{
    private const int ShortCommit = 7;

    public ValidationMode ModeIn(FlowOfAProject flow) => workItem.ValidationModeChosen ?? flow.ValidationMode;

    public AcceptDetails? Accept =>
        workItem.AcceptedAt is { } at ? new AcceptDetails(workItem.AcceptedHead ?? "", workItem.AcceptedByUserId, workItem.AcceptedByGitHubLogin, at, workItem.AcceptedWith) : null;

    public ValidationDetails? DetailsIn(FlowOfAProject flow) =>
        workItem.IsAChild
            ? null
            : new ValidationDetails(ModeIn(flow), workItem.ValidationModeChosen is not null, workItem.ValidatingHead, workItem.Validation, Accept,
                workItem.MergeStartedAt is not null);

    private bool IsInValidate => workItem.Phase == PhaseName.Validate && workItem.State != WorkItemState.Done;

    private bool QueuedToMerge => IsInValidate && workItem.State == WorkItemState.QueuedToMerge;

    private bool MayStillLeaveTheQueue => QueuedToMerge && workItem.MergeStartedAt is null;

    internal bool ComesAfter(PhaseName phase, FlowOfAProject flow) =>
        !workItem.IsAChild && flow.Has(PhaseName.Validate)
        && phase is PhaseName.Implement or PhaseName.Review or PhaseName.Integrate or PhaseName.Showcase;

    internal List<FlowStep> Enter(WorkItemPullRequest open, FlowOfAProject flow, DateTimeOffset now)
    {
        workItem.Phase = PhaseName.Validate;
        workItem.Step = null;
        workItem.ValidatingHead = workItem.Head;
        return [new EnterPhase(PhaseName.Validate), .. ModeIn(flow) == ValidationMode.Autonomous ? QueueOrAwaitItsBlockers(open) : AwaitAnAccept(now)];
    }

    public UsersDecision AcceptAt(string head, Guid byUserId, DateTimeOffset now, IReadOnlyList<string>? acceptedWithIt = null)
    {
        if (workItem.IsAChild)
        {
            return UsersDecision.Refused($"{workItem.Key} is validated with its root.");
        }

        var awaited = workItem.State == WorkItemState.AwaitsValidation || ((QueuedToMerge || BlockedHere) && Accept is null) || IsMergedUnverified;
        if (!awaited)
        {
            return UsersDecision.Refused(Accept is null ? $"{workItem.Key} waits for no Validation." : $"{workItem.Key} is already accepted.");
        }

        if (workItem.ValidatingHead is { } judged && judged != head.Trim())
        {
            return UsersDecision.Refused($"{workItem.Key} waits for Validation at {Short(judged)}, not {Short(head)}: look at it again.");
        }

        var wasAwaitingAnAccept = workItem.State == WorkItemState.AwaitsValidation;
        Record(workItem.ValidatingHead ?? head.Trim(), byUserId, null, now);
        if (IsMergedUnverified)
        {
            workItem.Validation = ValidationStanding.Accepted;
            return UsersDecision.Taken([.. workItem.StopAwaiting(), new ReportValidation(ValidationReportKind.Accepted, workItem.AcceptedHead!, byUserId, AfterItsMerge: true)]);
        }

        List<FlowStep> steps = [new ReportValidation(ValidationReportKind.Accepted, workItem.AcceptedHead!, byUserId)];

        return wasAwaitingAnAccept
            ? UsersDecision.Taken([.. workItem.StopAwaiting(), .. QueueOrAwaitItsBlockers(workItem.PullRequest!), AwaitTheMerge(now, acceptedWithIt ?? []), .. steps])
            : UsersDecision.Taken([.. steps, .. BlockedHere ? [new CheckTheBlockers()] : Array.Empty<FlowStep>()]);
    }

    internal List<FlowStep> AcceptWith(string upper, Guid byUserId, DateTimeOffset now)
    {
        var head = workItem.ValidatingHead ?? workItem.Head ?? "";
        var steps = workItem.StopAwaiting();
        Record(head, byUserId, null, now);
        workItem.AcceptedWith = upper;
        workItem.State = WorkItemState.AwaitsTheStack;
        return [.. steps, new ReportValidation(ValidationReportKind.Accepted, head, byUserId, upper)];
    }

    public IReadOnlyList<FlowStep> HearItsStack(WorkItem upper, FlowOfAProject flow, DateTimeOffset now)
    {
        if (workItem.AcceptedWith != upper.Key || workItem.State == WorkItemState.Done)
        {
            return [];
        }

        if (upper is { State: WorkItemState.Done, PullRequest: { State: PullRequestState.Merged } merged })
        {
            return MergedWith(upper.Key, merged, now);
        }

        if (upper.Validate.Accept is not null && upper.Validate.WaitsForItsMergeHere)
        {
            return [];
        }

        var accept = Accept!;
        ForgetTheAccept();
        var waitingAgain = workItem.State != WorkItemState.AwaitsTheStack ? []
            : ModeIn(flow) == ValidationMode.Autonomous ? QueueOrAwaitItsBlockers(workItem.PullRequest!)
            : AwaitAnAccept(now);
        return [.. waitingAgain, new ReportValidation(ValidationReportKind.Withdrawn, accept.Head, accept.ByUserId, upper.Key)];
    }

    private List<FlowStep> MergedWith(string upper, WorkItemPullRequest merged, DateTimeOffset now)
    {
        var steps = workItem.StopAwaiting();
        workItem.State = WorkItemState.Done;
        workItem.DoneAt = now;
        workItem.Validation = ValidationStanding.Accepted;
        List<FlowStep> closing = workItem.PullRequest is null ? [] : [new CloseAsMergedWith(upper, merged)];
        return [.. steps, new ReachMainBranch(), new ReportMerged(merged), .. closing];
    }

    internal List<FlowStep> CheckingItsStack() => workItem.BlockedByRequests.Count > 0 ? [new CheckTheStack()] : [];

    public UsersDecision Withdraw(Guid byUserId, FlowOfAProject flow, DateTimeOffset now)
    {
        if (workItem.AcceptedWith is { } upper)
        {
            return UsersDecision.Refused($"{workItem.Key} was accepted with {upper}: withdraw {upper}'s Accept to withdraw it.");
        }

        if (Accept is not { } accept || !(QueuedToMerge || BlockedHere))
        {
            return UsersDecision.Refused($"{workItem.Key} has no Accept waiting for its merge to withdraw.");
        }

        if (workItem.MergeStartedAt is not null)
        {
            return UsersDecision.Refused($"{workItem.Key}'s merge has started, so its Accept can no longer be withdrawn.");
        }

        ForgetTheAccept();
        var report = new ReportValidation(ValidationReportKind.Withdrawn, accept.Head, byUserId);
        return ModeIn(flow) == ValidationMode.Autonomous
            ? UsersDecision.Taken([report, .. CheckingItsStack()])
            : UsersDecision.Taken([.. workItem.StopAwaiting(), .. Unqueueing(), .. AwaitAnAccept(now), report, .. CheckingItsStack()]);
    }

    public UsersDecision Correct(string whatToChange, IReadOnlyList<int> failedChecks, Guid byUserId)
    {
        if (workItem.IsAChild)
        {
            return UsersDecision.Refused($"{workItem.Key} is validated with its root.");
        }

        if (string.IsNullOrWhiteSpace(whatToChange))
        {
            return UsersDecision.Refused("A Correction takes what to change.");
        }

        if (!WaitsForItsMergeHere && workItem.State != WorkItemState.Done)
        {
            return UsersDecision.Refused(
                $"{workItem.Key} has nothing to correct yet: a Correction is filed once its work waits for Validation or is done.");
        }

        var checks = workItem.Showcase.Guide?.Checks ?? [];
        if (failedChecks.FirstOrDefault(place => place < 1 || place > checks.Count) is var missing and not 0)
        {
            return UsersDecision.Refused($"{workItem.Key}'s guide has no check {missing}.");
        }

        List<FlowStep> stopping = IsMergedUnverified && workItem.WaitingFor == WaitKind.Validation ? workItem.StopAwaiting() : [];
        return UsersDecision.Taken([
            .. stopping,
            new FileTheCorrection(whatToChange.Trim(), [.. failedChecks.Distinct().Order().Select(place => checks[place - 1].Criterion)], byUserId),
        ]);
    }

    public UsersDecision Choose(ValidationMode? mode, FlowOfAProject flow, DateTimeOffset now)
    {
        if (workItem.IsAChild)
        {
            return UsersDecision.Refused($"{workItem.Key} follows its root's Validation mode.");
        }

        if (workItem.State == WorkItemState.Done)
        {
            return UsersDecision.Refused($"{workItem.Key} is done; its Validation mode no longer changes anything.");
        }

        workItem.ValidationModeChosen = mode;
        return UsersDecision.Taken(FollowTheMode(flow, now));
    }

    public IReadOnlyList<FlowStep> HearLabelled(ValidationMode mode, bool removed, FlowOfAProject flow, DateTimeOffset now) =>
        !removed ? Choose(mode, flow, now).Steps
        : workItem.ValidationModeChosen == mode ? Choose(null, flow, now).Steps
        : [];

    public IReadOnlyList<FlowStep> FollowTheMode(FlowOfAProject flow, DateTimeOffset now)
    {
        if (workItem.State == WorkItemState.AwaitsValidation && IsInValidate && ModeIn(flow) == ValidationMode.Autonomous)
        {
            return [.. workItem.StopAwaiting(), .. QueueOrAwaitItsBlockers(workItem.PullRequest!)];
        }

        if (MayStillLeaveTheQueue && Accept is null && ModeIn(flow) == ValidationMode.Gated)
        {
            return [new Unqueue(workItem.PullRequest!), .. AwaitAnAccept(now)];
        }

        if (BlockedHere && Accept is null && ModeIn(flow) == ValidationMode.Gated)
        {
            return AwaitAnAccept(now);
        }

        return [];
    }

    public IReadOnlyList<FlowStep> HearMergeStarted(DateTimeOffset now)
    {
        if (QueuedToMerge)
        {
            workItem.MergeStartedAt = now;
        }

        return [];
    }

    internal bool WaitsForItsMergeHere =>
        IsInValidate && workItem.State is WorkItemState.AwaitsValidation or WorkItemState.QueuedToMerge or WorkItemState.Blocked or WorkItemState.AwaitsTheStack;

    private bool BlockedHere => IsInValidate && workItem.State == WorkItemState.Blocked;

    internal List<FlowStep> QueueOnceItsBlockersMerged() => BlockedHere ? QueueTheMerge(workItem.PullRequest!) : [];

    internal List<FlowStep> HearHeadMoved(FlowOfAProject flow, DateTimeOffset now)
    {
        if (!WaitsForItsMergeHere || workItem.MergeStartedAt is not null || workItem.PullRequest is not { } pullRequest)
        {
            return [];
        }

        return [.. Leave(), .. AgainAtTheHead(pullRequest, flow, now)];
    }

    internal List<FlowStep> HearMergeRefused(MergeRefusal refusal, string why, string? head, FlowOfAProject flow, DateTimeOffset now)
    {
        var pullRequest = workItem.PullRequest!;
        workItem.Head = head ?? workItem.Head;
        var leaving = Leave();
        return refusal switch
        {
            MergeRefusal.HeadMoved => [.. leaving, .. AgainAtTheHead(pullRequest, flow, now)],
            MergeRefusal.Conflicting => [.. leaving, .. workItem.Merge.ResolveTheConflict(pullRequest.Url, flow, now)],
            _ => [.. leaving, .. AwaitAMergeOnGitHub(pullRequest, why, now)],
        };
    }

    internal List<FlowStep> Leave()
    {
        List<FlowStep> steps = MayStillLeaveTheQueue && workItem.PullRequest is { } pullRequest ? [new Unqueue(pullRequest)] : [];
        List<FlowStep> stack = Accept is not null && workItem.AcceptedWith is null ? CheckingItsStack() : [];
        ForgetTheAccept();
        workItem.MergeStartedAt = null;
        return [.. steps, .. workItem.StopAwaiting(), .. stack];
    }

    internal List<FlowStep> Conclude(MergedBy? by, bool mergedBySofa, DateTimeOffset now)
    {
        if (workItem.IsAChild)
        {
            return [];
        }

        if (by is not null || (Accept is null && !mergedBySofa))
        {
            Record(workItem.Head ?? workItem.ValidatingHead ?? "", by?.UserId, by?.Login, now);
        }

        if (Accept is not null)
        {
            workItem.Validation = ValidationStanding.Accepted;
            return [];
        }

        workItem.Validation = ValidationStanding.Unverified;
        return [workItem.Await(Guid.CreateVersion7(), WaitKind.Validation,
            $"Validate {workItem.Key}: it merged into the main branch Unverified, under Autonomous. Accept it, or file a Correction.",
            workItem.PullRequestUrl ?? workItem.RequestUrl, now)];
    }

    private bool IsMergedUnverified => workItem.State == WorkItemState.Done && workItem.Validation == ValidationStanding.Unverified;

    private List<FlowStep> AgainAtTheHead(WorkItemPullRequest pullRequest, FlowOfAProject flow, DateTimeOffset now) =>
        flow.Showcases ? workItem.Showcase.Enter(flow, now) : Enter(pullRequest, flow, now);

    private List<FlowStep> Unqueueing() => QueuedToMerge ? [new Unqueue(workItem.PullRequest!)] : [];

    private List<FlowStep> QueueOrAwaitItsBlockers(WorkItemPullRequest open) =>
        workItem.BlockedByRequests.Count > 0 ? workItem.Blocks.AwaitThem() : QueueTheMerge(open);

    private List<FlowStep> QueueTheMerge(WorkItemPullRequest open)
    {
        workItem.State = WorkItemState.QueuedToMerge;
        return [new QueueToMerge(open, workItem.ValidatingHead)];
    }

    private List<FlowStep> AwaitAnAccept(DateTimeOffset now)
    {
        workItem.State = WorkItemState.AwaitsValidation;
        var shown = workItem.Showcase.Guide is null ? "its pull request shows" : "its Validation guide and its Preview show";
        return [workItem.Await(Guid.CreateVersion7(), WaitKind.Validation,
            $"Validate {workItem.Key}: {shown} what changed at {Short(workItem.ValidatingHead)}. Accept it to merge it into the main branch, or file a Correction.",
            workItem.PullRequestUrl ?? workItem.RequestUrl, now)];
    }

    private AwaitUser AwaitTheMerge(DateTimeOffset now, IReadOnlyList<string> acceptedWithIt) =>
        workItem.Await(Guid.CreateVersion7(), WaitKind.AcceptedToMerge,
            $"Accepted at {Short(workItem.AcceptedHead)}: Sofa merges {WhenItMerges(acceptedWithIt)} The Accept can be withdrawn until its merge starts.",
            workItem.PullRequestUrl ?? workItem.RequestUrl, now);

    private string WhenItMerges(IReadOnlyList<string> acceptedWithIt) =>
        acceptedWithIt.Count > 0 ? $"it into the main branch with {Together(acceptedWithIt)}, below it in its Stack, in one merge."
        : BlockedHere ? "it into the main branch once every Request blocking it has merged."
        : $"{workItem.PullRequestUrl} into the main branch next.";

    internal static string Together(IReadOnlyList<string> keys) =>
        keys.Count == 1 ? keys[0] : $"{string.Join(", ", keys.Take(keys.Count - 1))} and {keys[^1]}";

    private List<FlowStep> AwaitAMergeOnGitHub(WorkItemPullRequest pullRequest, string why, DateTimeOffset now)
    {
        workItem.State = WorkItemState.AwaitsUser;
        return [workItem.Await(Guid.CreateVersion7(), WaitKind.MergeRefused,
            $"Sofa couldn't merge its pull request {pullRequest.Url} into the main branch: {why.Trim()} Merge it there on GitHub to go on.", pullRequest.Url, now)];
    }

    private void Record(string head, Guid? byUserId, string? byGitHubLogin, DateTimeOffset now)
    {
        workItem.AcceptedHead = head;
        workItem.AcceptedByUserId = byUserId;
        workItem.AcceptedByGitHubLogin = byGitHubLogin;
        workItem.AcceptedAt = now;
    }

    private void ForgetTheAccept()
    {
        workItem.AcceptedHead = null;
        workItem.AcceptedByUserId = null;
        workItem.AcceptedByGitHubLogin = null;
        workItem.AcceptedAt = null;
        workItem.AcceptedWith = null;
    }

    private static string Short(string? commit) => commit is { Length: > ShortCommit } ? commit[..ShortCommit] : commit ?? "its head";
}
