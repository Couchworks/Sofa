namespace Sofa.Connections.Data;

public sealed class UsedGitHubReturn
{
    public required Guid Nonce { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }
}
