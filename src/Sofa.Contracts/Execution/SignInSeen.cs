namespace Sofa.Contracts.Execution;

public sealed record SignInSeen(bool SignedIn, DateTimeOffset? EndsAt);
