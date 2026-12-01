namespace Sofa.Contracts.Flow;

public sealed record AgentDetails(
    Guid Id,
    string Name,
    AgentRole Role,
    string Instructions,
    Vendor Vendor,
    string Model,
    AgentRegistrationState Registration,
    string? RegistrationRefusedBecause);
