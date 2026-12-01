namespace Sofa.Contracts.Flow;

public sealed record ConfigureAgent(
    Guid WorkspaceId, string Key, Guid AgentId, AgentRole Role, string Instructions, Vendor Vendor, string Model);
