namespace Sofa.Contracts.Flow;

public sealed record RequestBlocks(IReadOnlyList<RequestBlock> BlockedBy, IReadOnlyList<RequestBlock> Blocking);
