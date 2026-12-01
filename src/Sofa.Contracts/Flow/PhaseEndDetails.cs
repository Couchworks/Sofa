namespace Sofa.Contracts.Flow;

public sealed record PhaseEndDetails(
    Guid RunId,
    PhaseName Phase,
    string Outcome,
    Gate Gate,
    PhaseEndStanding Standing,
    DateTimeOffset EndedAt,
    Guid? DecidedByUserId,
    string? Comment,
    DateTimeOffset? DecidedAt,
    bool RanOutOfRounds = false,
    IReadOnlyList<PlannedChild>? Children = null);
