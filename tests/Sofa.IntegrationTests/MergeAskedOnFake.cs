namespace Sofa.IntegrationTests;

public sealed record MergeAskedOnFake(string Repository, long Number, string? Sha, string? MergeAction);
