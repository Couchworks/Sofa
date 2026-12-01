using Sofa.Contracts.Flow;

namespace Sofa.Flow.Diagnostics;

public sealed record TestRunStarted(Guid RunId, Guid AgentId, string Model, Sandbox Sandbox, Guid? WorkItemId, string? WorkItemKey);
