namespace Sofa.Code.MergeQueue;

public sealed record MergeConcluded(MergeOutcome Outcome, string Why, string? MergeCommit, string? Head = null);
