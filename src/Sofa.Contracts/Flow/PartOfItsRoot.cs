namespace Sofa.Contracts.Flow;

public sealed record PartOfItsRoot(
    int Place, string Covers, IReadOnlyList<string> AcceptanceCriteria, IReadOnlyList<string> BlockedBy, IReadOnlyList<Guid> RunsOfItsRootItReads);
