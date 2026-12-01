namespace Sofa.Contracts.Code;

public sealed record MakeIntegrationBranch(Guid WorkspaceId, Guid ProjectId, string RootKey, string Branch);
