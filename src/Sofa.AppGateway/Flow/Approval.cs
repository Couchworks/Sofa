namespace Sofa.AppGateway.Flow;

public sealed record Approval(IReadOnlyList<Guid>? HeldBack);
