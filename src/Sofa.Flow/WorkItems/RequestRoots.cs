using Sofa.Contracts.Flow;

namespace Sofa.Flow.WorkItems;

public static class RequestRoots
{
    public static bool Done(IReadOnlyCollection<WorkItem> roots) => roots.All(r => r.State == WorkItemState.Done);

    public static WorkItem? LastStillOpen(IReadOnlyCollection<WorkItem> roots) =>
        roots.Where(r => r.State != WorkItemState.Done).ToList() is [var last] ? last : null;
}
