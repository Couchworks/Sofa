namespace Sofa.Contracts.Flow;

public sealed record FindingDetails(
    int Number,
    int Round,
    Guid RaisedByRunId,
    Guid? ReviewerId,
    string? ReviewerName,
    string Title,
    string Detail,
    bool Blocking,
    string? File,
    int? FromLine,
    int? ToLine,
    DateTimeOffset RaisedAt,
    Settlement? SettledAs,
    string? Reason,
    Guid? SettledByRunId,
    Guid? SettledByUserId,
    DateTimeOffset? SettledAt,
    int? FixRound,
    string? FollowUpUrl,
    string? FollowUpKey = null);
