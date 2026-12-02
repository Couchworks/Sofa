namespace Sofa.Connections.Data;

public sealed class ApiKey
{
    public required Guid Id { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required string Vendor { get; init; }

    public required string SealedKey { get; init; }

    public required DateTimeOffset SavedAt { get; init; }
}
