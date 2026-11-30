namespace Sofa.Flow.WorkItems;

public sealed record ChildWorkItemDone(Guid WorkspaceId, Guid RootId, Guid ChildId);
