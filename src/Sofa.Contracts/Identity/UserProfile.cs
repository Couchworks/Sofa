namespace Sofa.Contracts.Identity;

public sealed record UserProfile(
    Guid Id, string Name, string? Email, string? GitHubLogin, IReadOnlyList<UserWorkspace> Workspaces);
