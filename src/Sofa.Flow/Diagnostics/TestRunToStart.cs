using Sofa.Contracts.Flow;

namespace Sofa.Flow.Diagnostics;

public sealed record TestRunToStart(
    Guid WorkspaceId,
    string ProjectKey,
    PhaseName Phase,
    Guid DelegatingUserId,
    Priority? Priority,
    string? Task,
    int? RetryLimit,
    string? WorkItemKey,
    string? PreviewAddress = null);
