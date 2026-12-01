namespace Sofa.Contracts.Code;

public sealed record RepositoryToken(
    string Token,
    DateTimeOffset ExpiresAt,
    IReadOnlyList<string> Repositories,
    RepositoryAccess Access,
    string? PushesTo,
    string? ChecksOut = null,
    IReadOnlyList<string>? AlsoPushesTo = null);
