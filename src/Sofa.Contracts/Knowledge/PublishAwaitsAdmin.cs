namespace Sofa.Contracts.Knowledge;

public sealed record PublishAwaitsAdmin(
    Guid PublishId,
    Guid WorkspaceId,
    Guid ProjectId,
    string ProjectKey,
    string WorkItemKey,
    string Title,
    string Why,
    string PullRequestUrl,
    DateTimeOffset Since);
