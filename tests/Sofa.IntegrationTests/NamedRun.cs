namespace Sofa.IntegrationTests;

public sealed record NamedRun<TRun>(TRun Run, string? WorkItemKey, string? ProjectKey, string? AgentName, string? RunnerName);
