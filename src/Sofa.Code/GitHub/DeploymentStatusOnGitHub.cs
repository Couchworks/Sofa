namespace Sofa.Code.GitHub;

public sealed record DeploymentStatusOnGitHub(
    long Id, string? State, string? Environment, string? EnvironmentUrl, string? LogUrl, string? TargetUrl, string? Description,
    DateTimeOffset? CreatedAt);
