namespace Sofa.Contracts.Flow;

public sealed record SendPhaseBack(Guid WorkspaceId, string ProjectKey, string WorkItemKey, PhaseName Phase, Guid ByUserId, string Comment);
