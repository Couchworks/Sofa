namespace Sofa.Contracts.Flow;

public static class PhaseOutcomes
{
    public static readonly Outcome Small = new("small", "the Request takes the Small Track: no Spec, and a plan by the Lead alone");
    public static readonly Outcome Full = new("full", "the Request takes the Full Track, through every Phase");
    public static readonly Outcome Specified = new("specified", "the spec is written, with its acceptance criteria");
    public static readonly Outcome Planned = new("planned", "the plan is written, with the decisions it makes");
    public static readonly Outcome Implemented = new("implemented", "the change is built and its pull request opened");
    public static readonly Outcome Agrees = new("agrees", "you stand behind the plan as it is");
    public static readonly Outcome Objects = new("objects", "the plan should change, for the objections your comment names");
    public static readonly Outcome Agreed = new("agreed", "the plan stands, every objection answered or overruled with your reason");
    public static readonly Outcome Revised = new("revised", "you revised the plan, for the Planners to comment on again");
    public static readonly Outcome Reviewed = new("reviewed", "you reviewed the change, raising each issue you found as a Finding, or none");
    public static readonly Outcome Integrated = new("integrated", "the conflict is resolved, the tests pass and the merge is pushed");
    public static readonly Outcome Settled = new("settled", "every Finding of the round is settled as fix, follow-up or dismiss, with its reason");
    public static readonly Outcome Showcased = new("showcased", "the Validation guide is written: each check shown in the Preview, with its steps and screenshot");

    public static IReadOnlyList<Outcome> Of(PhaseName phase) => phase switch
    {
        PhaseName.Triage => [Small, Full],
        PhaseName.Spec => [Specified],
        PhaseName.Plan => [Planned],
        PhaseName.Implement => [Implemented],
        PhaseName.Review => [Reviewed],
        PhaseName.Integrate => [Integrated],
        PhaseName.Showcase => [Showcased],
        PhaseName.Validate => [],
        _ => throw new ArgumentOutOfRangeException(nameof(phase), phase, "Sofa knows no such Phase."),
    };

    public static IReadOnlyList<Outcome> Of(PhaseName phase, PatternStep step) => step switch
    {
        PatternStep.Comment => [Agrees, Objects],
        PatternStep.Revision => [Agreed, Revised],
        PatternStep.Triage => [Settled],
        _ => Of(phase),
    };

    public static Outcome? Named(PhaseName phase, string? name) => Named(phase, PatternStep.Solo, name);

    public static Outcome? Named(PhaseName phase, PatternStep step, string? name) =>
        Of(phase, step).FirstOrDefault(outcome => string.Equals(outcome.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));
}
