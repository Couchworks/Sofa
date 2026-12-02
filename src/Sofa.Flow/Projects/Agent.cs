using Sofa.Contracts.Flow;
using Sofa.Contracts.Identity;

namespace Sofa.Flow.Projects;

public sealed class Agent
{
    public required Guid Id { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required Guid ProjectId { get; init; }

    public required string Name { get; init; }

    public required Guid OwnerTeamId { get; init; }

    public required AgentRole Role { get; set; }

    public required string Instructions { get; set; }

    public required Vendor Vendor { get; set; }

    public required string Model { get; set; }

    public AgentRegistrationState Registration { get; set; } = AgentRegistrationState.Pending;

    public string? RegistrationRefusedBecause { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public void HeardFromIdentity(AgentRegistrationAnswer registration)
    {
        Registration = registration.Registered ? AgentRegistrationState.Registered : AgentRegistrationState.Refused;
        RegistrationRefusedBecause = registration.RefusedBecause;
    }

    public void AskIdentityAgain()
    {
        Registration = AgentRegistrationState.Pending;
        RegistrationRefusedBecause = null;
    }
}
