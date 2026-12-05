namespace Sofa.Flow.WorkItems;

public sealed record BlockingRequestMoved(Guid WorkspaceId, Guid ProjectId, Guid RequestId, bool HeadMoved);
