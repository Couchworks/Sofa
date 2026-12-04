using Sofa.Contracts.Flow;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.Flow.WorkItems;

public sealed class WorkItemSplit(WorkItem workItem)
{
    public IReadOnlyList<Guid> RunsItsChildrenRead =>
        [.. new[] { PhaseName.Spec, PhaseName.Plan }.Select(phase => workItem.PhaseEnds.LastOrDefault(e => e.Phase == phase)?.RunId).OfType<Guid>()];

    public IReadOnlyList<PlannedChild> ChildrenOfThePlan =>
        workItem.PhaseEnds.LastOrDefault(e => e.Phase == PhaseName.Plan) is { } planned
            ? workItem.Runs.SingleOrDefault(r => r.RunId == planned.RunId)?.Children ?? []
            : [];

    public IReadOnlyList<WorkItem> Children(int firstNumber, DateTimeOffset now)
    {
        var planned = ChildrenOfThePlan;
        var ids = planned.Select(_ => Guid.CreateVersion7()).ToList();
        var projectKey = workItem.Key[..workItem.Key.LastIndexOf('-')];
        return [.. planned.Select((child, at) => new WorkItem
        {
            Id = ids[at],
            WorkspaceId = workItem.WorkspaceId,
            ProjectId = workItem.ProjectId,
            Number = firstNumber + at,
            Key = WorkItem.KeyOf(projectKey, firstNumber + at),
            Title = WorkItemRules.TitleOf(child.Title),
            RequestId = workItem.RequestId,
            RequestRepository = workItem.RequestRepository,
            RequestNumber = workItem.RequestNumber,
            RequestUrl = workItem.RequestUrl,
            DelegatingUserId = workItem.DelegatingUserId,
            OpenedAt = now,
            ParentId = workItem.Id,
            PlaceInPlan = at + 1,
            Covers = child.Covers,
            AcceptanceCriteria = [.. child.Criteria],
            BlockedBy = [.. child.Blockers.Select(place => ids[place - 1])],
            Track = workItem.Track,
            TrackChosenByAUser = workItem.TrackChosenByAUser,
            IntegrationBranch = workItem.IntegrationBranch,
            State = workItem.IntegrationBranch is null ? WorkItemState.AwaitsDelegation : WorkItemState.AwaitsIntegrationBranch,
        })];
    }

    public IReadOnlyList<FlowStep> HearSiblingsDone(IReadOnlyCollection<Guid> done, FlowOfAProject flow, DateTimeOffset now) =>
        workItem.State == WorkItemState.Blocked && workItem.BlockedBy.All(done.Contains) ? BeginItsPart(flow, now) : [];

    public IReadOnlyList<FlowStep> HearChildrenDone(int done, int children, FlowOfAProject flow, DateTimeOffset now)
    {
        if (workItem.State != WorkItemState.AwaitsChildren || done < children)
        {
            return [];
        }

        if (workItem.IntegrationBranch is not null && flow.Showcases)
        {
            return [new OpenRootPullRequest(), .. workItem.Showcase.Enter(flow, now)];
        }

        if (workItem.IntegrationBranch is not null && flow.Has(PhaseName.Integrate))
        {
            workItem.State = WorkItemState.AwaitsPullRequest;
            workItem.Phase = PhaseName.Integrate;
            workItem.Step = null;
            return [new EnterPhase(PhaseName.Integrate), new OpenRootPullRequest()];
        }

        if (workItem.IntegrationBranch is not null)
        {
            workItem.State = WorkItemState.AwaitsPullRequest;
            return [new OpenRootPullRequest()];
        }

        workItem.State = WorkItemState.Done;
        workItem.DoneAt = now;
        return [new ReachMainBranch()];
    }

    internal List<FlowStep> BeginItsPart(FlowOfAProject flow, DateTimeOffset now) =>
        flow.After(PhaseName.Plan, workItem.Track) is { } first ? workItem.Enter(first, flow, now) : [];
}
