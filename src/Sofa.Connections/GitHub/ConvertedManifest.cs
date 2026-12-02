namespace Sofa.Connections.GitHub;

public sealed record ConvertedManifest(
    long Id,
    string Slug,
    string Name,
    string HtmlUrl,
    string ClientId,
    string ClientSecret,
    string? WebhookSecret,
    string Pem,
    GitHubAccount Owner);
