using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Execution;

public sealed record RunDetails(
    Guid Id,
    Guid WorkspaceId,
    Guid ProjectId,
    Guid WorkItemId,
    PhaseName Phase,
    Guid AgentId,
    string Model,
    Sandbox Sandbox,
    Guid DelegatingUserId,
    Priority Priority,
    RunState State,
    string? Why,
    RefusedAs? RefusedAs,
    Guid? RunnerId,
    int Attempt,
    int RetriesLeft,
    Guid? RetryOf,
    Guid? RetriedBy,
    bool WaitsForRetry,
    string? Outcome,
    AskedQuestion? Question,
    DateTimeOffset QueuedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? EndedAt,
    string? Brief = null,
    RunFigures? Figures = null);
