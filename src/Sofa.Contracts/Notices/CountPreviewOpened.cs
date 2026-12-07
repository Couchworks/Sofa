namespace Sofa.Contracts.Notices;

public sealed record CountPreviewOpened(Guid OpeningId, Guid WorkspaceId, Guid ProjectId, Guid WorkItemId, DateTimeOffset At);
