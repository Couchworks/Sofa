namespace Sofa.Contracts.Identity;

public sealed record AgentOwner(AgentOwnerKind Kind, Guid Id)
{
    public static AgentOwner User(Guid userId) => new(AgentOwnerKind.User, userId);

    public static AgentOwner Team(Guid teamId) => new(AgentOwnerKind.Team, teamId);
}
