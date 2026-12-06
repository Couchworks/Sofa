using System.ComponentModel;

namespace Sofa.Contracts.Knowledge;

public sealed record Proposals(
    [property: Description("New decisions the work makes, each as a decision file would hold it; none if it makes none.")]
    IReadOnlyList<ProposedDecision>? Decisions = null,
    [property: Description("New Terms for the glossary, or Terms it redefines; none if it names nothing new.")]
    IReadOnlyList<ProposedTerm>? Terms = null)
{
    public IReadOnlyList<ProposedDecision> DecisionsProposed => Decisions ?? [];

    public IReadOnlyList<ProposedTerm> TermsProposed => Terms ?? [];
}
