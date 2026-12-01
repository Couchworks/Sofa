namespace Sofa.Contracts.Connections;

public sealed record GitHubUserAccount(long Id, string Login, string? Name, string? VerifiedPrimaryEmail);
