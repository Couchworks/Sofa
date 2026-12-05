using Sofa.Contracts.Flow;
using Sofa.Flow.Projects;

namespace Sofa.Flow.Runs;

public sealed record BriefOfARun(
    Project Project,
    WorkItems.WorkItem WorkItem,
    Phase Phase,
    Agent Agent,
    PatternStep Step = PatternStep.Solo,
    IReadOnlyList<PanelRun>? Panel = null,
    string? ResolvingConflictOf = null,
    DiscussionRound? Discussion = null,
    ReviewInBrief? Review = null,
    PartOfASplit? Part = null,
    IntegrationInBrief? Integration = null,
    IReadOnlyList<string>? BuildsOn = null,
    FollowUpInBrief? FollowUp = null);
