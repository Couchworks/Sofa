namespace Sofa.Code.GitHub;

public sealed record MergeAsked(bool Accepted, bool AlreadyMerged, string? Refusal);
