namespace Sofa.Contracts.Flow;

public sealed record SetVendorOrder(Guid WorkspaceId, string Key, IReadOnlyList<Vendor> Order);
