namespace Sofa.Contracts.Flow;

public sealed record WithdrawAccept(Guid WorkspaceId, string ProjectKey, string WorkItemKey, Guid ByUserId);
