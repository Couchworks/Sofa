namespace Sofa.Contracts.Flow;

public sealed record SetPackageHosts(Guid WorkspaceId, string Key, IReadOnlyList<string> Hosts);
