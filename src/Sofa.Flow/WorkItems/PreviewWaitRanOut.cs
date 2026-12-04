namespace Sofa.Flow.WorkItems;

public sealed record PreviewWaitRanOut(Guid WorkspaceId, Guid WorkItemId, DateTimeOffset Since);
