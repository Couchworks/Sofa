namespace Sofa.Contracts.Flow;

public sealed record AcceptWorkItem(Guid WorkspaceId, string ProjectKey, string WorkItemKey, string Head, Guid ByUserId);
