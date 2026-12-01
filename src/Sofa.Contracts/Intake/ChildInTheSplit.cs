namespace Sofa.Contracts.Intake;

public sealed record ChildInTheSplit(string Key, string Title, IReadOnlyList<string> BlockedBy);
