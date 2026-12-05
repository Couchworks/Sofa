using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.Flow.WorkItems;

public sealed class WorkItemMerge(WorkItem workItem)
{
    public const int MostIntegrationsInARow = 3;

    private bool IsARootIntoTheMainBranch => !workItem.IsAChild && workItem.State != WorkItemState.AwaitsChildren;

    internal bool OpensFromItsIntegrationBranch => !workItem.IsAChild && workItem.IntegrationBranch is not null && workItem.State != WorkItemState.AwaitsChildren;

    public IReadOnlyList<FlowStep> HearWhetherItMerges(WorkItemPullRequest pullRequest, bool merges, DateTimeOffset now, FlowOfAProject? flow = null)
    {
        var conflictAwaited = workItem.State == WorkItemState.AwaitsUser && workItem.WaitingFor == WaitKind.PullRequestConflicting;
        if (!merges && workItem.State is WorkItemState.AwaitsPullRequest or WorkItemState.QueuedToMerge or WorkItemState.AwaitsPreview
            or WorkItemState.AwaitsValidation)
        {
            return ResolveTheConflict(pullRequest.Url, flow, now);
        }

        if (!merges || !conflictAwaited)
        {
            return [];
        }

        return (workItem.MergesIntoAnIntegrationBranch, flow) switch
        {
            (true, { } itsFlow) => [.. workItem.StopAwaiting(), .. workItem.Enter(PhaseName.Review, itsFlow, now)],
            (false, { } itsFlow) when workItem.Showcase.ComesAfter(PhaseName.Showcase, itsFlow) => [.. workItem.StopAwaiting(), .. workItem.Showcase.Enter(itsFlow, now)],
            (false, { } itsFlow) when workItem.Validate.ComesAfter(PhaseName.Review, itsFlow) && pullRequest is { State: Contracts.Code.PullRequestState.Open, IntoDefaultBranch: true } =>
                [.. workItem.StopAwaiting(), .. workItem.Validate.Enter(pullRequest, itsFlow, now)],
            _ => [.. workItem.StopAwaiting(), .. AwaitThePullRequest()],
        };
    }

    public IReadOnlyList<FlowStep> HearMergeRefused(MergeRefusal refusal, string why, FlowOfAProject flow, DateTimeOffset now, string? head = null)
    {
        if (workItem.State != WorkItemState.QueuedToMerge || workItem.PullRequestUrl is not { } url)
        {
            return [];
        }

        if (workItem.Phase == PhaseName.Validate)
        {
            return workItem.Validate.HearMergeRefused(refusal, why, head, flow, now);
        }

        if (refusal == MergeRefusal.HeadMoved)
        {
            return workItem.Enter(PhaseName.Review, flow, now);
        }

        if (refusal == MergeRefusal.Conflicting)
        {
            return ResolveTheConflict(url, flow, now);
        }

        workItem.State = WorkItemState.AwaitsUser;
        return [workItem.Await(Guid.CreateVersion7(), WaitKind.MergeRefused,
            $"Sofa couldn't merge its pull request {url} into {workItem.IntegrationBranch}: {why.Trim()} Merge it there on GitHub to go on.", url, now)];
    }

    internal List<FlowStep> ResolveTheConflict(string url, FlowOfAProject? flow, DateTimeOffset now)
    {
        List<FlowStep> leaving = workItem.Validate.WaitsForItsMergeHere ? workItem.Validate.Leave() : [];
        if (flow is null || !flow.Has(PhaseName.Integrate) || !(workItem.MergesIntoAnIntegrationBranch || IsARootIntoTheMainBranch))
        {
            return [.. leaving, .. AwaitAConflictResolved(url, now)];
        }

        return IntegrationsInARow < MostIntegrationsInARow
            ? [.. leaving, .. workItem.Enter(PhaseName.Integrate, flow, now)]
            : [.. leaving, .. AwaitAConflictResolved(url, now, $" It still did after its Integrator resolved it {MostIntegrationsInARow} times in a row.")];
    }

    internal int IntegrationsInARow =>
        workItem.PhaseEnds.OrderBy(e => e.EndedAt).AsEnumerable().Reverse().TakeWhile(e => e.Phase == PhaseName.Integrate).Count();

    internal List<FlowStep> AwaitAConflictResolved(string url, DateTimeOffset now, string afterIntegrating = "")
    {
        workItem.State = WorkItemState.AwaitsUser;
        var against = workItem.MergesIntoAnIntegrationBranch ? $"its Integration branch {workItem.IntegrationBranch}" : "the main branch";
        return [workItem.Await(Guid.CreateVersion7(), WaitKind.PullRequestConflicting, $"Its pull request {url} conflicts with {against}.{afterIntegrating}", url, now)];
    }

    public UsersDecision Resolve(Guid byUserId, FlowOfAProject flow, DateTimeOffset now)
    {
        if (workItem.State != WorkItemState.AwaitsUser || workItem.WaitingFor != WaitKind.PullRequestConflicting || workItem.PullRequestUrl is not { } url)
        {
            return UsersDecision.Refused($"{workItem.Key}'s pull request has no conflict to resolve.");
        }

        return UsersDecision.Taken([
            .. workItem.StopAwaiting(),
            .. workItem.StartStep(PhaseName.Implement, PatternStep.Solo, [flow.PhaseOf(PhaseName.Implement).Cast], now, resolvingConflictOf: url),
        ]);
    }

    public IReadOnlyList<FlowStep> HearPullRequest(WorkItemPullRequest pullRequest, DateTimeOffset now, FlowOfAProject? flow = null, MergedBy? by = null)
    {
        if (workItem.State == WorkItemState.Done)
        {
            return [];
        }

        var heardBefore = workItem.PullRequestUrl is not null;
        workItem.PullRequestRepository = pullRequest.Repository;
        workItem.PullRequestNumber = pullRequest.Number;
        workItem.PullRequestUrl = pullRequest.Url;
        workItem.PullRequestState = pullRequest.State;
        workItem.PullRequestIntoDefaultBranch = pullRequest.IntoDefaultBranch;
        workItem.PullRequestBaseBranch = pullRequest.BaseBranch;
        var closedBefore = workItem.State == WorkItemState.AwaitsUser && workItem.WaitingFor == WaitKind.PullRequestClosedUnmerged;
        List<FlowStep> closingTheIssue = !heardBefore && !workItem.IsAChild && pullRequest is { State: Contracts.Code.PullRequestState.Open, IntoDefaultBranch: true }
            ? [new CloseTheIssueOnMerge(pullRequest)]
            : [];
        return [.. closingTheIssue, .. Heard(pullRequest, heardBefore, closedBefore, now, flow, by)];
    }

    private List<FlowStep> Heard(WorkItemPullRequest pullRequest, bool heardBefore, bool closedBefore, DateTimeOffset now, FlowOfAProject? flow, MergedBy? by) =>
        pullRequest.State switch
        {
            Contracts.Code.PullRequestState.Open when closedBefore =>
                [.. workItem.StopAwaiting(), .. AwaitOrQueue(pullRequest, now), .. ValidatedOnceOpen(pullRequest, flow, now)],
            Contracts.Code.PullRequestState.Open when workItem.State == WorkItemState.AwaitsPullRequest && workItem.MergesIntoAnIntegrationBranch =>
                Queue(pullRequest, now),
            Contracts.Code.PullRequestState.Open when (workItem.State == WorkItemState.AwaitsPullRequest || workItem.Phase == PhaseName.Showcase) && OpensFromItsIntegrationBranch && !heardBefore =>
                [new ReportRootPullRequest(pullRequest), .. ValidatedOnceOpen(pullRequest, flow, now)],
            Contracts.Code.PullRequestState.Open => ValidatedOnceOpen(pullRequest, flow, now),
            Contracts.Code.PullRequestState.Merged when MergedWhereItGoes(pullRequest)
                && (workItem.Phase is PhaseName.Implement or PhaseName.Review or PhaseName.Integrate or PhaseName.Showcase or PhaseName.Validate
                    || OpensFromItsIntegrationBranch)
                && workItem.State != WorkItemState.Running =>
                Finish(pullRequest, now, by),
            Contracts.Code.PullRequestState.ClosedUnmerged when workItem.State is WorkItemState.AwaitsPullRequest or WorkItemState.QueuedToMerge
                or WorkItemState.AwaitsValidation =>
                [.. workItem.Validate.WaitsForItsMergeHere ? workItem.Validate.Leave() : [], .. ClosedUnmerged(pullRequest, now)],
            _ => [],
        };

    private List<FlowStep> ValidatedOnceOpen(WorkItemPullRequest open, FlowOfAProject? flow, DateTimeOffset now) =>
        flow is not null && open.IntoDefaultBranch && workItem.State == WorkItemState.AwaitsPullRequest && workItem.Phase is { } phase
        && workItem.Validate.ComesAfter(phase, flow)
            ? workItem.Validate.Enter(open, flow, now)
            : [];

    internal bool MergedWhereItGoes(WorkItemPullRequest pullRequest) =>
        pullRequest.State == Contracts.Code.PullRequestState.Merged
        && (workItem.MergesIntoAnIntegrationBranch ? pullRequest.BaseBranch == workItem.IntegrationBranch : pullRequest.IntoDefaultBranch);

    internal List<FlowStep> AwaitOrQueue(WorkItemPullRequest open, DateTimeOffset now) =>
        workItem.MergesIntoAnIntegrationBranch ? Queue(open, now) : AwaitThePullRequest();

    internal List<FlowStep> Queue(WorkItemPullRequest open, DateTimeOffset now)
    {
        if (open.BaseBranch != workItem.IntegrationBranch)
        {
            workItem.State = WorkItemState.AwaitsUser;
            return [workItem.Await(Guid.CreateVersion7(), WaitKind.MergeRefused,
                $"Its pull request {open.Url} goes into {open.BaseBranch}, not its Integration branch {workItem.IntegrationBranch}, so Sofa won't merge it. "
                + $"Merge it into {workItem.IntegrationBranch} on GitHub to go on.", open.Url, now)];
        }

        workItem.State = WorkItemState.QueuedToMerge;
        return [new QueueToMerge(open)];
    }

    internal List<FlowStep> AwaitThePullRequest()
    {
        workItem.State = WorkItemState.AwaitsPullRequest;
        return [];
    }

    internal List<FlowStep> ClosedUnmerged(WorkItemPullRequest pullRequest, DateTimeOffset now)
    {
        workItem.State = WorkItemState.AwaitsUser;
        return [workItem.Await(Guid.CreateVersion7(), WaitKind.PullRequestClosedUnmerged,
            $"Its pull request {pullRequest.Url} was closed without being merged.", pullRequest.Url, now)];
    }

    internal List<FlowStep> Finish(WorkItemPullRequest pullRequest, DateTimeOffset now, MergedBy? by = null)
    {
        var mergedBySofa = workItem.State == WorkItemState.QueuedToMerge;
        var steps = workItem.StopAwaiting();
        workItem.State = WorkItemState.Done;
        workItem.DoneAt = now;
        if (workItem.IsAChild)
        {
            steps.Add(new ChildDone());
            return steps;
        }

        steps.Add(new ReachMainBranch());
        steps.Add(new ReportMerged(pullRequest));
        steps.AddRange(workItem.Validate.Conclude(by, mergedBySofa, now));
        return [.. steps, .. workItem.Validate.CheckingItsStack()];
    }
}
