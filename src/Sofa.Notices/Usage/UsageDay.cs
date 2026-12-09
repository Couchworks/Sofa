using Sofa.Contracts.Notices;

namespace Sofa.Notices.Usage;

public sealed class UsageDay
{
    public required Guid Id { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required DateOnly Day { get; init; }

    public required UsageBreakdown KeptBy { get; init; }

    public required Guid SubjectId { get; init; }

    public string SubjectName { get; init; } = "";

    public required UsageFigures Figures { get; set; }

    public uint Version { get; private set; }
}
