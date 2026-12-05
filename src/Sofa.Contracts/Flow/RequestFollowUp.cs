namespace Sofa.Contracts.Flow;

public sealed record RequestFollowUp(string Key, string Title, WorkItemState State, PhaseName? Phase, string FollowsUpKey, int Finding);
