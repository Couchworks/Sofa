namespace Sofa.Contracts.Knowledge;

public sealed record DecisionRead(string Repository, string File, string Commit, int Number, string Text);
