namespace Sofa.Contracts.Flow;

public sealed record GrantOneMoreFixRound(Guid WorkspaceId, string ProjectKey, string WorkItemKey, Guid ByUserId);
