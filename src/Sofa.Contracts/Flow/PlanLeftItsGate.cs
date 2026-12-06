namespace Sofa.Contracts.Flow;

public sealed record PlanLeftItsGate(
    Guid WorkspaceId,
    Guid WorkItemId,
    Guid RunId,
    PlanGateOutcome Outcome,
    Guid? ByUserId,
    IReadOnlyList<Guid> HeldBack,
    DateTimeOffset At);
