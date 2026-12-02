namespace Sofa.Execution.Runs;

public sealed record QueuePlan(IReadOnlyList<RunToStart> ToStart, IReadOnlyDictionary<Guid, string> WaitingBecause);
