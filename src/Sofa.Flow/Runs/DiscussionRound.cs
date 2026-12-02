namespace Sofa.Flow.Runs;

public sealed record DiscussionRound(int Round, int Rounds, Guid PlanRunId, IReadOnlyList<PanelRun> Comments);
