namespace Sofa.Contracts.Flow;

public sealed record RequestBlock(string Key, string Title, WorkItemState State, PhaseName? Phase, bool OfACorrection);
