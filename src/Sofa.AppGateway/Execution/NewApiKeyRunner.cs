namespace Sofa.AppGateway.Execution;

public sealed record NewApiKeyRunner(string? Name, string? ApiKey, int? RunsAtOnce, bool ForTheTeam);
