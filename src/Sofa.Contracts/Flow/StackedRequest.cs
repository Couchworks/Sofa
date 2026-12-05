namespace Sofa.Contracts.Flow;

public sealed record StackedRequest(string Key, string Title, WorkItemState State, PhaseName? Phase, bool Accepted, string? AcceptedWith);
