namespace Sofa.Contracts.Code;

public sealed record IntegrationBranchAnswer(Guid WorkspaceId, Guid ProjectId, string RootKey, string Branch);
