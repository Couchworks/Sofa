namespace Sofa.Contracts.Flow;

public sealed record CodeProviderBinding(Guid ConnectionId, IReadOnlyList<string> Repositories);
