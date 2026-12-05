namespace Sofa.Contracts.Flow;

public sealed record RequestStack(IReadOnlyList<StackedRequest> Below, IReadOnlyList<StackedRequest> Above);
