using Sofa.Contracts.Flow;

namespace Sofa.Flow.WorkItems;

public sealed record BlockingRequest(Guid RequestId, string Key, PhaseName? Phase, WorkItemState State)
{
    public static BlockingRequest Of(WorkItem root) => new(root.RequestId, root.Key, root.Phase, root.State);

    public bool Merged => State == WorkItemState.Done;

    public bool ReadyToBeBuiltOn => Merged || Phase == PhaseName.Validate;

    public string Branch => IntegrationBranches.Of(Key);
}
