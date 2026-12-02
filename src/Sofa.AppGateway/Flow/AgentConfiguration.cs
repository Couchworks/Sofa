using Sofa.Contracts.Flow;

namespace Sofa.AppGateway.Flow;

public sealed record AgentConfiguration(AgentRole Role, string? Instructions, Vendor Vendor, string? Model);
