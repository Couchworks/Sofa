using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;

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
    IReadOnlyList<ShowcaseCheck>? Checks = null,
    Guid? ProjectId = null,
    string? WorkItemKey = null,
    Proposals? Proposals = null,
    RunFigures? Figures = null,
    int Screenshots = 0,
    Guid? AgentId = null,
    Guid? RunnerId = null,
    DateTimeOffset? EndedAt = null,
    Vendor? Vendor = null,
    string? Model = null);
