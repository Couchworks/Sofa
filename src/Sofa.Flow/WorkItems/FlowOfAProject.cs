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

public sealed record FlowOfAProject(IReadOnlyList<PhaseInFlow> Phases)
{
    public const int SmallestPanel = 2;

    public const int FinishedRunsAPanelGoesOnWith = 2;

    public const int DefaultDiscussionRounds = 2;

    public const int DefaultFixRounds = 2;

    public const int FinishedRunsASmallReviewGoesOnWith = 1;

    public PhaseName? First => InOrder.FirstOrDefault()?.Name;

    public PhaseInFlow PhaseOf(PhaseName phase) => Phases.Single(p => p.Name == phase);

    public PhaseName? After(PhaseName phase, Track? track) =>
        InOrder.SkipWhile(p => p.Name != phase).Skip(1).FirstOrDefault(p => !SkippedOn(track, p.Name) && !EnteredOnlyWhenItsWorkComes(p.Name))?.Name;

    public static bool EnteredOnlyWhenItsWorkComes(PhaseName phase) => phase == PhaseName.Integrate;

    public Gate GateOf(PhaseName phase, Track? track)
    {
        var configured = PhaseOf(phase).Gate;
        return track == Track.Small && phase == PhaseName.Plan && configured == Gate.Approve ? Gate.ReviewAfterwards : configured;
    }

    public bool Has(PhaseName phase) => Phases.Any(p => p.Name == phase);

    public bool ReviewsAndTriages(PhaseName phase) => Has(phase) && PhaseOf(phase).Pattern == Pattern.ReviewAndTriage;

    public static int FinishedRunsToGoOnWith(PhaseName phase, Track? track) =>
        phase == PhaseName.Review && track == Track.Small ? FinishedRunsASmallReviewGoesOnWith : FinishedRunsAPanelGoesOnWith;

    public bool RunsAPanel(PhaseName phase, Track? track) =>
        PhaseOf(phase) is { Pattern: Pattern.Panel or Pattern.ReviewAndTriage } panelled
        && panelled.PanelCast.Count >= SmallestPanel
        && !(track == Track.Small && phase == PhaseName.Plan);

    public static bool SkippedOn(Track? track, PhaseName phase) => track == Track.Small && phase == PhaseName.Spec;

    public static bool Reports(PhaseName phase) => phase is PhaseName.Spec or PhaseName.Plan or PhaseName.Implement;

    public static Track? TrackOf(string outcome) =>
        outcome == PhaseOutcomes.Small.Name ? Track.Small
        : outcome == PhaseOutcomes.Full.Name ? Track.Full
        : null;

    private IEnumerable<PhaseInFlow> InOrder => Phases.OrderBy(p => p.Position);
}
