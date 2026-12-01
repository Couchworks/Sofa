namespace Sofa.Contracts.Flow;

public sealed record ConfigurePhase(
    Guid WorkspaceId,
    string Key,
    PhaseName Phase,
    Guid CastAgentId,
    Gate Gate,
    Sandbox Sandbox,
    string? Instructions = null,
    IReadOnlyList<Guid>? Panel = null,
    int? DiscussionRounds = null,
    int? FixRounds = null);
