namespace Sofa.Contracts.Flow;

public sealed record ChangeTrack(Guid WorkspaceId, string ProjectKey, string WorkItemKey, Track Track, Guid ByUserId);
