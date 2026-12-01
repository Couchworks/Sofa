namespace Sofa.ArchitectureTests;

public static class Gateways
{
    public const string App = "AppGateway";
    public const string Agent = "AgentGateway";

    public static readonly IReadOnlySet<string> Both = new HashSet<string> { App, Agent };
}
