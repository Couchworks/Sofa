using Sofa.Contracts.Flow;

namespace Sofa.Flow.WorkItems;

public sealed record BlockingRequest(Guid RequestId, string Key, PhaseName? Phase, WorkItemState State, string? AcceptedWith = null)
{
    public static BlockingRequest Of(WorkItem root) => new(root.RequestId, root.Key, root.Phase, root.State, root.AcceptedWith);

    public bool Merged => State == WorkItemState.Done;

    public bool MergesBefore(string key) => Merged || AcceptedWith == key;

    public bool ReadyToBeBuiltOn => Merged || Phase == PhaseName.Validate;

    public string Branch => IntegrationBranches.Of(Key);
}
