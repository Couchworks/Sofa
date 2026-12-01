namespace Sofa.Contracts.Flow;

public sealed record WorkItemNoLongerAwaitsUser(Guid WaitId, Guid WorkspaceId, Guid WorkItemId, DateTimeOffset At);
