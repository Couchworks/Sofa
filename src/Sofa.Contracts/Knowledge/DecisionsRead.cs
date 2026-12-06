namespace Sofa.Contracts.Knowledge;

public sealed record DecisionsRead(string Repository, string Folder, string Commit, IReadOnlyList<DecisionSummary> Decisions);
