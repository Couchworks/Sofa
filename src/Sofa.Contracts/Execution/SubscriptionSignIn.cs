namespace Sofa.Contracts.Execution;

public sealed record SubscriptionSignIn(bool SignedIn, DateTimeOffset? EndsAt, DateTimeOffset? CheckedAt);
