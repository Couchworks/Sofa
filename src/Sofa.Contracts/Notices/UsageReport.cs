namespace Sofa.Contracts.Notices;

public sealed record UsageReport(DateOnly From, DateOnly To, UsageBreakdown By, IReadOnlyList<UsageRow> Rows, UsageFigures Total);
