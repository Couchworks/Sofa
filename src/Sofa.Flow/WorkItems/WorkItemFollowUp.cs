using Sofa.Contracts.Flow;

namespace Sofa.Flow.WorkItems;

public sealed class WorkItemFollowUp(WorkItem workItem)
{
    public static WorkItem Of(WorkItem raisedIn, WorkItem itsRoot, int finding, int number, DateTimeOffset now)
    {
        var projectKey = itsRoot.Key[..itsRoot.Key.LastIndexOf('-')];
        return new WorkItem
        {
            Id = Guid.CreateVersion7(),
            WorkspaceId = itsRoot.WorkspaceId,
            ProjectId = itsRoot.ProjectId,
            Number = number,
            Key = WorkItem.KeyOf(projectKey, number),
            Title = WorkItemRules.TitleOf(raisedIn.Findings.Single(f => f.Number == finding).Title),
            RequestId = itsRoot.RequestId,
            RequestRepository = itsRoot.RequestRepository,
            RequestNumber = itsRoot.RequestNumber,
            RequestUrl = itsRoot.RequestUrl,
            DelegatingUserId = itsRoot.DelegatingUserId,
            OpenedAt = now,
            ValidationModeChosen = itsRoot.ValidationModeChosen,
            FollowsUp = raisedIn.Id,
            FollowsUpFinding = finding,
            FollowedUpMerged = itsRoot.State == WorkItemState.Done,
        };
    }

    internal bool WaitsForWhatItFollowsUp => workItem.IsAFollowUp && !workItem.FollowedUpMerged;

    internal IReadOnlyList<FlowStep> Begin(FlowOfAProject flow, DateTimeOffset now)
    {
        workItem.Track = Track.Small;
        return flow.Has(PhaseName.Plan) ? workItem.Enter(PhaseName.Plan, flow, now) : workItem.GoOnFrom(PhaseName.Plan, flow, now);
    }

    internal List<FlowStep> AwaitWhatItFollowsUp()
    {
        workItem.State = WorkItemState.Blocked;
        workItem.Step = null;
        return [];
    }

    public IReadOnlyList<FlowStep> HearFollowedUpMerged(FlowOfAProject flow, DateTimeOffset now)
    {
        if (!WaitsForWhatItFollowsUp)
        {
            return [];
        }

        workItem.FollowedUpMerged = true;
        return workItem.State == WorkItemState.Blocked ? workItem.GoOnPastThePlan(flow, now) : [];
    }
}
