namespace Sofa.Contracts.Identity;

public sealed record AddUserByGitHubLogin(Guid WorkspaceId, string GitHubLogin);
