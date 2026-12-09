using Sofa.Contracts.Flow;

namespace Sofa.AppGateway.Flow;

public sealed record ProjectsVendorOrder(IReadOnlyList<Vendor>? Order);
