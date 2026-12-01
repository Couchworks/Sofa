namespace Sofa.Contracts.Flow;

public sealed record GoOnWithoutRun(Guid WorkspaceId, string ProjectKey, string WorkItemKey, Guid RunId, Guid ByUserId);
