namespace Sofa.Intake.Reports;

public sealed record LabelTheCorrection(Guid ConnectionId, string Repository, long Number, string Label);
