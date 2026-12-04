namespace Sofa.Contracts.Code;

public sealed record PreviewFailed(
    Guid WorkspaceId, Guid ProjectId, string ProjectKey, string WorkItemKey, string Commit, string? Description, string? LogUrl);
