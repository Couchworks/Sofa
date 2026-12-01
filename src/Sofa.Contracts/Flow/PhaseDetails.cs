namespace Sofa.Contracts.Flow;

public sealed record PhaseDetails(
    PhaseName Name,
    int Position,
    Pattern Pattern,
    Guid CastAgentId,
    Gate Gate,
    Sandbox Sandbox,
    string Instructions,
    IReadOnlyList<Guid> Panel,
    int? DiscussionRounds,
    int? FixRounds);
