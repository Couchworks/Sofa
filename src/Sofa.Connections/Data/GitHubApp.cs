namespace Sofa.Connections.Data;

public sealed class GitHubApp
{
    public required long Id { get; init; }

    public required string Slug { get; init; }

    public required string Name { get; init; }

    public required string OwnerLogin { get; init; }

    public required string HtmlUrl { get; init; }

    public required string ClientId { get; init; }

    public required string SealedPrivateKey { get; init; }

    public required string SealedWebhookSecret { get; init; }

    public required string SealedClientSecret { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? DeliveriesCheckedUntil { get; set; }
}
