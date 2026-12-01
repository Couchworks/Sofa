namespace Sofa.Contracts.Notices;

public sealed record InboxItemSummary(
    Guid Id,
    string Kind,
    string For,
    Guid SubjectId,
    string ProjectKey,
    string? WorkItemKey,
    string Title,
    string Detail,
    string Url,
    DateTimeOffset RaisedAt);
