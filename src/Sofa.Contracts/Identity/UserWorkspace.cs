namespace Sofa.Contracts.Identity;

public sealed record UserWorkspace(Guid Id, string Name, bool IsAdmin, IReadOnlyList<UserTeam> Teams);
