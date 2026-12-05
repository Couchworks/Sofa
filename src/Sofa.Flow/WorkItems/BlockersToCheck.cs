namespace Sofa.Flow.WorkItems;

public sealed record BlockersToCheck(Guid WorkspaceId, Guid WorkItemId, bool ABlockerMoved);
