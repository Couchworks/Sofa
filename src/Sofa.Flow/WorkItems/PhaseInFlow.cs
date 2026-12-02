using Sofa.Contracts.Flow;

namespace Sofa.Flow.WorkItems;

public sealed record PhaseInFlow(
    PhaseName Name,
    int Position,
    Gate Gate,
    Guid Cast,
    Pattern Pattern = Pattern.Solo,
    IReadOnlyList<Guid>? Panel = null,
    int DiscussionRounds = FlowOfAProject.DefaultDiscussionRounds,
    int FixRounds = FlowOfAProject.DefaultFixRounds)
{
    public IReadOnlyList<Guid> PanelCast => Panel ?? [];
}
