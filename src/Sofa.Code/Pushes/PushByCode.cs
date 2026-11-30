namespace Sofa.Code.Pushes;

public enum CodesPush
{
    Undoing,
    IntegrationBranch,
    Merge,
}

public sealed class PushByCode
{
    public required Guid Id { get; init; }

    public required string Repository { get; init; }

    public required string Ref { get; init; }

    public required string LeavesItAt { get; init; }

    public required CodesPush Why { get; init; }

    public required DateTimeOffset MadeAt { get; init; }

    public static PushByCode Leaving(string repository, string gitRef, string leavesItAt, CodesPush why, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        Repository = repository,
        Ref = gitRef,
        LeavesItAt = leavesItAt,
        Why = why,
        MadeAt = now,
    };
}
