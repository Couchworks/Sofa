namespace Sofa.Contracts.Code;

public sealed record OpenIntegrationPullRequest(
    Guid WorkspaceId, Guid ProjectId, string RootKey, string Title, string Branch, string Body);
