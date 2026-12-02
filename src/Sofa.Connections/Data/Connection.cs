namespace Sofa.Connections.Data;

public sealed class Connection
{
    public const string GitHub = "GitHub";

    public required Guid Id { get; init; }

    public required Guid WorkspaceId { get; init; }

    public string System { get; init; } = GitHub;

    public required long GitHubInstallationId { get; init; }

    public required string Account { get; set; }

    public required string AccountType { get; set; }

    public required DateTimeOffset AddedAt { get; init; }

    public DateTimeOffset? SuspendedAt { get; set; }
}
