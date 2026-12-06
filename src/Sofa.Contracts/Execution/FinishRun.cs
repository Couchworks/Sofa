using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;

namespace Sofa.Contracts.Execution;

public sealed record FinishRun(
    Guid RunId,
    Guid AgentId,
    string Outcome,
    string Contribution,
    IReadOnlyList<string> AttachmentPaths,
    IReadOnlyList<RaisedFinding>? Findings = null,
    IReadOnlyList<SettlementOfAFinding>? Settlements = null,
    IReadOnlyList<PlannedChild>? Children = null,
    IReadOnlyList<ShowcaseCheck>? Checks = null,
    Proposals? Proposals = null);
