using System.ComponentModel;
using ModelContextProtocol.Server;
using Sofa.AgentGateway.Knowledge;
using Sofa.Contracts.AgentGateway;

namespace Sofa.AgentGateway.Mcp;

[McpServerToolType]
public sealed class KnowledgeTools(IHttpContextAccessor http, KnowledgeReads knowledge)
{
    [McpServerTool(Name = SofaTools.ReadGlossaryName, ReadOnly = true, Idempotent = true)]
    [Description("Reads the Project's glossary as it is on its main branch: its Terms, each with its definition and the words to avoid. Use its Terms in what you write.")]
    public Task<string> ReadGlossary(CancellationToken cancellation)
    {
        var run = OnlyWhileTheRunRuns.RunServedTo(http.HttpContext!);
        return knowledge.GlossaryAsync(run.WorkspaceId, run.ProjectId, cancellation);
    }

    [McpServerTool(Name = SofaTools.ListDecisionsName, ReadOnly = true, Idempotent = true)]
    [Description("Lists the Project's decisions as they are on its main branch: each one's number, title and whether a later one supersedes it. Read those touching your work with read_decision.")]
    public Task<string> ListDecisions(CancellationToken cancellation)
    {
        var run = OnlyWhileTheRunRuns.RunServedTo(http.HttpContext!);
        return knowledge.DecisionsAsync(run.WorkspaceId, run.ProjectId, cancellation);
    }

    [McpServerTool(Name = SofaTools.ReadDecisionName, ReadOnly = true, Idempotent = true)]
    [Description("Reads one of the Project's decisions, by its number, as it is on its main branch. Follow what it decides.")]
    public Task<string> ReadDecision(
        [Description("The decision's number, as list_decisions gives it, such as 1 for 0001.")] int number,
        CancellationToken cancellation)
    {
        var run = OnlyWhileTheRunRuns.RunServedTo(http.HttpContext!);
        return knowledge.DecisionAsync(run.WorkspaceId, run.ProjectId, number, cancellation);
    }
}
