namespace Sofa.Identity.GitHub;

public sealed class GitHubAuthorization
{
    public required string StateHash { get; init; }

    public Guid? LinkingUserId { get; init; }

    public string? ReturnUrl { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }
}
