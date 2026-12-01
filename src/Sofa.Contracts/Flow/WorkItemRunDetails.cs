namespace Sofa.Contracts.Flow;

public sealed record WorkItemRunDetails(
    Guid RunId,
    PhaseName Phase,
    DateTimeOffset StartedAt,
    Guid? RetryOf,
    string? EndedAs,
    DateTimeOffset? EndedAt,
    PatternStep Step = PatternStep.Solo,
    Guid? AgentId = null,
    string? AgentName = null,
    bool GoneOnWithout = false,
    int Round = 0);
