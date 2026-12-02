using Sofa.Contracts.Flow;

namespace Sofa.AppGateway.Flow;

public sealed record PhaseConfiguration(
    Guid CastAgentId,
    Gate Gate,
    Sandbox Sandbox,
    string? Instructions = null,
    IReadOnlyList<Guid>? Panel = null,
    int? DiscussionRounds = null,
    int? FixRounds = null);
