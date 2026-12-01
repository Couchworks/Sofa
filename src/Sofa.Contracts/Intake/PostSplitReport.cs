namespace Sofa.Contracts.Intake;

public sealed record PostSplitReport(Guid RequestId, string WorkItemKey, IReadOnlyList<ChildInTheSplit> Children);
