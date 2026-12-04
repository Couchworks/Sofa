using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Execution;

public sealed record RunEnded(
    Guid RunId,
    Guid WorkspaceId,
    Guid WorkItemId,
    PhaseName Phase,
    RunState State,
    string? Why,
    RefusedAs? RefusedAs,
    Guid? RetriedBy,
    string? Outcome,
    AskedQuestion? Question,
    Guid? RetryOf = null,
    IReadOnlyList<RaisedFinding>? Findings = null,
    IReadOnlyList<SettlementOfAFinding>? Settlements = null,
    IReadOnlyList<PlannedChild>? Children = null,
    IReadOnlyList<ShowcaseCheck>? Checks = null);
