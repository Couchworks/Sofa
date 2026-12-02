using Sofa.Contracts.Flow;

namespace Sofa.Flow.WorkItems;

public sealed class WorkItemDiscussion(WorkItem workItem)
{
    internal bool Discusses(PhaseName phase, FlowOfAProject flow) =>
        flow.PhaseOf(phase).DiscussionRounds > 0
        && !workItem.PhaseEnds.Any(e => e.Phase == phase && e.Standing == PhaseEndStanding.SentBack);

    internal List<FlowStep> StartComments(PhaseName phase, int round, DateTimeOffset now) =>
        workItem.StartStep(phase, PatternStep.Comment, PlannersWhoseRunsFinishedOnThePanelOf(phase), now, round);

    internal List<Guid> PlannersWhoseRunsFinishedOnThePanelOf(PhaseName phase) =>
    [
        .. workItem.Runs.Where(r => r is { Step: PatternStep.Panel, AgentId: not null, Outcome: not null } && r.Phase == phase)
            .OrderBy(r => r.PlaceInStep)
            .Select(r => r.AgentId!.Value)
            .Distinct(),
    ];

    public WorkItemRun PlanUnderDiscussion(PhaseName phase) =>
        workItem.Runs.Where(r => r.Phase == phase && r.Step is PatternStep.Synthesis or PatternStep.Revision && r.Outcome is not null)
            .OrderBy(r => r.Round)
            .ThenBy(r => r.StartedAt)
            .Last();

    internal int ObjectionsOpenIn(PhaseName phase, int round) =>
        workItem.Runs.Count(r => r.Phase == phase && r.Step == PatternStep.Comment && r.Round == round && r.Outcome == PhaseOutcomes.Objects.Name);
}
