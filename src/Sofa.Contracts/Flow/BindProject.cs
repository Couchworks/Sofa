namespace Sofa.Contracts.Flow;

public sealed record BindProject(Guid WorkspaceId, string Key, RequestProviderBinding Requests, CodeProviderBinding Code);
