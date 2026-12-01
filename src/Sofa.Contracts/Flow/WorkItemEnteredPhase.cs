namespace Sofa.Contracts.Flow;

public sealed record WorkItemEnteredPhase(Guid WorkItemId, Guid WorkspaceId, Guid RequestId, string Key, PhaseName Phase, bool OfAChild = false);
