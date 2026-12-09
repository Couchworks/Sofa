namespace Sofa.Contracts.Execution;

public sealed record RunFigures(int Turns, long DurationMs, decimal Cost, bool AtApiPrices, IReadOnlyList<ModelTokens> Models, bool Unpriced = false);
