using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;

namespace Sofa.Execution.Levels;

public sealed class MappedLevel
{
    public required Guid WorkspaceId { get; init; }

    public required Vendor Vendor { get; init; }

    public required Level Level { get; init; }

    public required string Model { get; set; }

    public ReasoningEffort? ReasoningEffort { get; set; }

    public DateTimeOffset ChangedAt { get; set; }

    public MappedModel Mapped => new(Vendor, Level, Model, ReasoningEffort);
}
