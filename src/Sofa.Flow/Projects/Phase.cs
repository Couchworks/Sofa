using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;

namespace Sofa.Flow.Projects;

public sealed class Phase
{
    public required Guid ProjectId { get; init; }

    public required PhaseName Name { get; init; }

    public required int Position { get; init; }

    public Pattern Pattern { get; set; } = Pattern.Solo;

    public required Guid CastAgentId { get; set; }

    public List<Guid> PanelAgentIds { get; set; } = [];

    public int DiscussionRounds { get; set; } = FlowOfAProject.DefaultDiscussionRounds;

    public int FixRounds { get; set; } = FlowOfAProject.DefaultFixRounds;

    public required Gate Gate { get; set; }

    public required Sandbox Sandbox { get; set; }

    public required string Instructions { get; set; }
}
