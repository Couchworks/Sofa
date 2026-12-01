namespace Sofa.Execution.Diagnostics;

public sealed record RunTokenForMadeUpRun(Guid RunId, Guid AgentId, string Token, TimeSpan ValidFor);
