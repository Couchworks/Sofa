namespace Sofa.Contracts.Code;

public sealed record PreviewReady(
    Guid WorkspaceId, Guid ProjectId, string ProjectKey, string WorkItemKey, string Commit, string Address);
