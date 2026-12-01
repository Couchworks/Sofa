namespace Sofa.Contracts.Flow;

public sealed record RequestProviderBinding(Guid ConnectionId, string Repository, string Label, bool KeepsIssueState = false);
