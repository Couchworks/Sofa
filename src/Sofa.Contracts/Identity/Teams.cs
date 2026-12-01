namespace Sofa.Contracts.Identity;

public sealed record WorkspaceTeam(Guid Id, string Name, IReadOnlyList<TeamUserSummary> Users);

public sealed record TeamUserSummary(Guid UserId, string Name, string? GitHubLogin);

public sealed record WorkspaceUserSummary(Guid UserId, string Name, string? Email, string? GitHubLogin, bool IsAdmin);

public sealed record TeamUserToAdd(Guid UserId);
