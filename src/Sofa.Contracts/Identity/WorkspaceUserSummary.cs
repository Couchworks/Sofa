namespace Sofa.Contracts.Identity;

public sealed record WorkspaceUserSummary(Guid UserId, string Name, string? Email, string? GitHubLogin, bool IsAdmin);
