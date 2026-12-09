namespace Sofa.Contracts.Notices;

public sealed record UsageRow(Guid? Id, UsageFigures Figures, string? Name = null);
