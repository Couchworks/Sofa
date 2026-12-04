namespace Sofa.Contracts.Connections;

public sealed record ConnectionSummary(
    Guid Id,
    string System,
    string Account,
    string AccountType,
    DateTimeOffset AddedAt,
    bool Suspended,
    IReadOnlyList<string>? MissingGrants = null);
