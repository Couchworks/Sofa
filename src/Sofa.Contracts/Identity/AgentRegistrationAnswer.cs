namespace Sofa.Contracts.Identity;

public sealed record AgentRegistrationAnswer(Guid AgentId, string? RefusedBecause)
{
    public bool Registered => RefusedBecause is null;

    public static AgentRegistrationAnswer Accepted(Guid agentId) => new(agentId, RefusedBecause: null);

    public static AgentRegistrationAnswer Refused(Guid agentId, string reason) => new(agentId, reason);
}
