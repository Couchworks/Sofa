using Sofa.Contracts.Notices;

namespace Sofa.AppGateway.Notices;

public sealed record NamedUsage(DateOnly From, DateOnly To, UsageBreakdown By, IReadOnlyList<NamedUsageRow> Rows, UsageFigures Total);
