using Sofa.Contracts.Flow;

namespace Sofa.AppGateway.Flow;

public sealed record AgentConfiguration(AgentRole Role, string? Instructions, Level Level, Vendor? PinnedVendor);
