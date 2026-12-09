namespace Sofa.Notices.Usage;

public sealed class Counted
{
    public required Guid Id { get; init; }

    public required DateTimeOffset At { get; init; }

    public bool ByVendorAndModel { get; set; }
}
