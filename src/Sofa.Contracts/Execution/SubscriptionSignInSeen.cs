namespace Sofa.Contracts.Execution;

public sealed record SubscriptionSignInSeen(
    Guid WorkspaceId, Guid UserId, Guid RunnerId, string RunnerName, bool SignedIn, DateTimeOffset? EndsAt, DateTimeOffset At);
