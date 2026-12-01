namespace Sofa.Contracts.AgentGateway;

public sealed record SofaTool(string Name, string Purpose)
{
    public string AsClaudeCodeNamesIt => $"mcp__{SofaTools.Server}__{Name}";
}
