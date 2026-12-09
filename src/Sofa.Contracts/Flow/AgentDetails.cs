namespace Sofa.Contracts.Flow;

public sealed record AgentDetails(
    Guid Id,
    string Name,
    AgentRole Role,
    string Instructions,
    Level Level,
    Vendor? PinnedVendor,
    AgentRegistrationState Registration,
    string? RegistrationRefusedBecause);
