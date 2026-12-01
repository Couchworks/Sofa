namespace Sofa.Contracts.Identity;

public sealed record TeamUserSummary(Guid UserId, string Name, string? GitHubLogin);
