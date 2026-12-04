namespace Sofa.Code.Previews;

public sealed class KeptPreviewStatus
{
    public required Guid Id { get; init; }

    public required string Repository { get; init; }

    public required string Environment { get; init; }

    public required string Commit { get; init; }

    public long StatusId { get; set; }

    public string State { get; set; } = "";

    public string? Address { get; set; }

    public string? LogUrl { get; set; }

    public string? Description { get; set; }

    public DateTimeOffset At { get; set; }
}
