namespace Sofa.Intake.Reports;

public sealed class FollowUpIssue
{
    public required Guid WorkItemId { get; init; }

    public required int Finding { get; init; }

    public required Guid RequestId { get; init; }

    public required string Repository { get; init; }

    public required long Number { get; init; }

    public required string Url { get; init; }

    public required DateTimeOffset FiledAt { get; init; }
}
