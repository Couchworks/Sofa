namespace Sofa.Contracts.Flow;

public sealed record ValidationGuide(Guid RunId, string? Commit, string? PreviewAddress, IReadOnlyList<ShowcaseCheck> Checks);
