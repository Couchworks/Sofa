namespace Sofa.Contracts.Flow;

public sealed record ApprovePhase(
    Guid WorkspaceId, string ProjectKey, string WorkItemKey, PhaseName Phase, Guid ByUserId, IReadOnlyList<Guid>? HeldBack = null);
