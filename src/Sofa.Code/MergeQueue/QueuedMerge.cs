namespace Sofa.Code.MergeQueue;

public sealed class QueuedMerge
{
    public required Guid Id { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required Guid ProjectId { get; init; }

    public required Guid ConnectionId { get; init; }

    public required string Repository { get; init; }

    public required long Number { get; init; }

    public required string WorkItemKey { get; init; }

    public required string IntoBranch { get; init; }

    public string? ExpectedHead { get; init; }

    public required DateTimeOffset QueuedAt { get; init; }

    public DateTimeOffset? MergingSince { get; set; }

    public Guid? PublishId { get; init; }

    public string? MainBranchAt { get; init; }

    public uint Version { get; private set; }
}
