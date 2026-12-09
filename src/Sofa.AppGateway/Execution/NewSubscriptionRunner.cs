using Sofa.Contracts.Flow;

namespace Sofa.AppGateway.Execution;

public sealed record NewSubscriptionRunner(string? Name, int? RunsAtOnce, Vendor? Vendor = null);
