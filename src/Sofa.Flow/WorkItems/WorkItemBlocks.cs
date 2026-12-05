using Sofa.Contracts.Flow;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.Flow.WorkItems;

public sealed class WorkItemBlocks(WorkItem workItem)
{
    internal bool WaitForItsBlockers => !workItem.IsAChild && workItem.BlockedByRequests.Count > 0;

    internal bool ItsWorkBegan =>
        workItem.State == WorkItemState.AwaitsIntegrationBranch
        || workItem.IntegrationBranch is not null
        || workItem.Runs.Any(r => r.Phase == PhaseName.Implement);

    private bool BlockedBeforeItsWork => workItem.State == WorkItemState.Blocked && workItem.Phase != PhaseName.Validate;

    public UsersDecision Add(WorkItem blocking, IReadOnlyCollection<WorkItem> rootsOfTheProject)
    {
        if (Unchangeable() is { } refusal)
        {
            return UsersDecision.Refused(refusal);
        }

        if (blocking.RequestId == workItem.RequestId)
        {
            return UsersDecision.Refused($"{workItem.Key} can't be blocked by itself.");
        }

        if (workItem.BlockedByRequests.Contains(blocking.RequestId))
        {
            return UsersDecision.Refused($"{blocking.Key} already blocks {workItem.Key}.");
        }

        if (ItsWorkBegan)
        {
            var from = workItem.BlockedByRequests.Count == 0 ? "from the main branch" : "on its Integration branch";
            return UsersDecision.Refused($"{workItem.Key}'s work has begun {from}, so it can no longer start from {blocking.Key}'s.");
        }

        if (RequestsBetween(blocking, rootsOfTheProject) is { } between)
        {
            var through = between.Count == 0 ? "" : $" through {string.Join(", ", between)}";
            return UsersDecision.Refused(
                $"{workItem.Key} can't be blocked by {blocking.Key}: {blocking.Key} is already blocked by {workItem.Key}{through}, so the Block would close a cycle.");
        }

        workItem.BlockedByRequests.Add(blocking.RequestId);
        return UsersDecision.Taken([]);
    }

    public UsersDecision Remove(WorkItem blocking)
    {
        if (Unchangeable() is { } refusal)
        {
            return UsersDecision.Refused(refusal);
        }

        if (!workItem.BlockedByRequests.Remove(blocking.RequestId))
        {
            return UsersDecision.Refused($"{blocking.Key} doesn't block {workItem.Key}.");
        }

        return UsersDecision.Taken(workItem.State == WorkItemState.Blocked ? [new CheckTheBlockers()] : []);
    }

    public IReadOnlyList<FlowStep> Hear(IReadOnlyList<BlockingRequest> blockers, bool aBlockerMoved, FlowOfAProject flow, DateTimeOffset now)
    {
        if (workItem.IsAChild || workItem.State == WorkItemState.Done)
        {
            return [];
        }

        var itsOwn = blockers.Where(b => workItem.BlockedByRequests.Contains(b.RequestId)).ToList();
        if (BlockedBeforeItsWork)
        {
            return itsOwn.All(b => b.ReadyToBeBuiltOn) ? BeginOn(itsOwn, flow, now) : [];
        }

        if (aBlockerMoved && ItsWorkBegan && Integrate(flow, now) is { Count: > 0 } integrating)
        {
            return integrating;
        }

        return workItem.State == WorkItemState.Blocked && blockers.All(b => b.MergesBefore(workItem.Key)) ? workItem.Validate.QueueOnceItsBlockersMerged() : [];
    }

    public IReadOnlyList<FlowStep> HearItsBranchMade(IReadOnlyList<string> conflicting, FlowOfAProject flow, DateTimeOffset now)
    {
        if (workItem.IsAChild || workItem.State != WorkItemState.AwaitsIntegrationBranch)
        {
            return [];
        }

        return conflicting.Count > 0 && flow.Has(PhaseName.Integrate)
            ? workItem.Enter(PhaseName.Integrate, flow, now)
            : workItem.GoOnPastThePlan(flow, now);
    }

    internal List<FlowStep> AwaitThem()
    {
        workItem.State = WorkItemState.Blocked;
        workItem.Step = null;
        return [new CheckTheBlockers()];
    }

    internal bool IntegrateOnceItsWorkIsDone(FlowOfAProject flow)
    {
        if (!workItem.BlockersMovedUnder || !flow.Has(PhaseName.Integrate))
        {
            return false;
        }

        workItem.BlockersMovedUnder = false;
        return true;
    }

    private List<FlowStep> BeginOn(List<BlockingRequest> blockers, FlowOfAProject flow, DateTimeOffset now)
    {
        var toMerge = blockers.Where(b => !b.Merged).Select(b => b.Branch).ToList();
        if (toMerge.Count == 0)
        {
            return workItem.GoOnPastThePlan(flow, now);
        }

        workItem.State = WorkItemState.AwaitsIntegrationBranch;
        return [new MakeItsBranch(toMerge)];
    }

    private List<FlowStep> Integrate(FlowOfAProject flow, DateTimeOffset now)
    {
        if (!flow.Has(PhaseName.Integrate))
        {
            return [];
        }

        var waitingInValidate = workItem.Validate.WaitsForItsMergeHere && workItem.MergeStartedAt is null;
        var waiting = waitingInValidate
            || workItem.State is WorkItemState.AwaitsPreview or WorkItemState.AwaitsPullRequest
            || workItem is { State: WorkItemState.AwaitsUser, WaitingFor: WaitKind.PreviewNotReady };
        if (!waiting)
        {
            workItem.BlockersMovedUnder = true;
            return [];
        }

        workItem.BlockersMovedUnder = false;
        var leaving = waitingInValidate ? workItem.Validate.Leave() : workItem.StopAwaiting();
        return [.. leaving, .. workItem.Enter(PhaseName.Integrate, flow, now)];
    }

    private string? Unchangeable() =>
        workItem.IsAChild ? $"{workItem.Key} is a child; Blocks between Requests are kept on their roots."
        : workItem.IsAFollowUp ? $"{workItem.Key} is a follow-up: it waits for the root it follows up to merge, and takes no Blocks of its own."
        : workItem.State == WorkItemState.Done ? $"{workItem.Key} is done; its Blocks no longer change anything."
        : null;

    private List<string>? RequestsBetween(WorkItem blocking, IReadOnlyCollection<WorkItem> rootsOfTheProject)
    {
        var byRequest = rootsOfTheProject.Where(r => !r.IsAChild).ToDictionary(r => r.RequestId);
        var cameFrom = new Dictionary<Guid, Guid> { [blocking.RequestId] = blocking.RequestId };
        var toVisit = new Queue<Guid>([blocking.RequestId]);
        while (toVisit.TryDequeue(out var visiting))
        {
            foreach (var next in byRequest.GetValueOrDefault(visiting)?.BlockedByRequests ?? [])
            {
                if (!cameFrom.TryAdd(next, visiting))
                {
                    continue;
                }

                if (next == workItem.RequestId)
                {
                    return PathBack(visiting, blocking.RequestId, cameFrom, byRequest);
                }

                toVisit.Enqueue(next);
            }
        }

        return null;
    }

    private static List<string> PathBack(Guid from, Guid start, Dictionary<Guid, Guid> cameFrom, Dictionary<Guid, WorkItem> byRequest)
    {
        var between = new List<string>();
        for (var at = from; at != start; at = cameFrom[at])
        {
            between.Add(byRequest.TryGetValue(at, out var root) ? root.Key : "?");
        }

        between.Reverse();
        return between;
    }
}
