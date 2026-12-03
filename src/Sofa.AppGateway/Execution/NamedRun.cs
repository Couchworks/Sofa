using Sofa.Contracts.Execution;

namespace Sofa.AppGateway.Execution;

public sealed record NamedRun(RunDetails Run, string? WorkItemKey, string? ProjectKey, string? AgentName, string? RunnerName);
