using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Sofa.Flow.Agents;

public static class AgentDiagnosticsEndpoints
{
    public static IEndpointRouteBuilder MapAgentDiagnostics(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/diagnostics/agents/{agentId:guid}", (Guid agentId) => agentId);
}
