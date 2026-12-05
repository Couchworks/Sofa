namespace Sofa.Contracts.Flow;

public sealed record AcceptDetails(string Head, Guid? ByUserId, string? ByGitHubLogin, DateTimeOffset At, string? With = null);
