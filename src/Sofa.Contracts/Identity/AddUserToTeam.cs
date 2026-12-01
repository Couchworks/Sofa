namespace Sofa.Contracts.Identity;

public sealed record AddUserToTeam(Guid WorkspaceId, Guid TeamId, Guid UserId);
