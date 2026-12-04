namespace Sofa.IntegrationTests;

public sealed record DeploymentStatusOnFake(
    string Repository, long DeploymentId, string Sha, string Environment, long Id, string State, string? EnvironmentUrl, string? LogUrl,
    string? Description);
