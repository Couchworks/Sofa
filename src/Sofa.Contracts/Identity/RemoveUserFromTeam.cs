namespace Sofa.Contracts.Identity;

public sealed record RemoveUserFromTeam(Guid WorkspaceId, Guid TeamId, Guid UserId);
