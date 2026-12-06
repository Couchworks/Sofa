namespace Sofa.Contracts.Knowledge;

public sealed record PublishNoLongerAwaitsAdmin(Guid PublishId, Guid WorkspaceId, DateTimeOffset At);
