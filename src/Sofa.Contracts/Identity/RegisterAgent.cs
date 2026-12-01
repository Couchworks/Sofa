namespace Sofa.Contracts.Identity;

public sealed record RegisterAgent(Guid AgentId, Guid WorkspaceId, string Name, AgentOwner Owner);
