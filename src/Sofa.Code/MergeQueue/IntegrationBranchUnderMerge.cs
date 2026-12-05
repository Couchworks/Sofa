namespace Sofa.Code.MergeQueue;

public sealed class IntegrationBranchUnderMerge
{
    public required Guid Id { get; init; }

    public required string Repository { get; init; }

    public required string Branch { get; init; }

    public required DateTimeOffset Since { get; init; }

    public static IntegrationBranchUnderMerge Of(string repository, string branch, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        Repository = repository,
        Branch = branch,
        Since = now,
    };
}
