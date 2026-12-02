using Sofa.Contracts.Intake;

namespace Sofa.AgentGateway.WorkItems;

public abstract record RequestRead
{
    public sealed record Now(RequestNow Request) : RequestRead;

    public sealed record Unread(string Why) : RequestRead;
}
