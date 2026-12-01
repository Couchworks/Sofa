namespace Sofa.Contracts.Identity;

public sealed record WorkspaceTeam(Guid Id, string Name, IReadOnlyList<TeamUserSummary> Users);
