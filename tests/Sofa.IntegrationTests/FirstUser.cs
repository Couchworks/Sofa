namespace Sofa.IntegrationTests;

public sealed record FirstUser(string Name, string Email, string Password, string WorkspaceName, string TeamName)
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public Guid TeamId { get; init; }

    public object SetupWith(string setupCode) =>
        new { setupCode, Name, Email, Password, WorkspaceName, TeamName };
}
