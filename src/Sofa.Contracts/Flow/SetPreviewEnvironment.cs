namespace Sofa.Contracts.Flow;

public sealed record SetPreviewEnvironment(Guid WorkspaceId, string Key, string? Environment);
