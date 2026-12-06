using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;

namespace Sofa.UnitTests.Contracts.Knowledge;

public class ProposalRulesTests
{
    public static readonly ProposedDecision SavedFiltersInStorage = new(
        "Saved filters live in the browser's storage", "A User saves a filter to pick it again.", "Keep saved filters in local storage.",
        "- A table of saved filters on the server", "- A saved filter stays on its device");

    public static readonly ProposedTerm SavedFilter = new("Saved filter", "A Filter a User named to pick again.", ["bookmark", "preset"], "Language");

    public static TheoryData<PhaseName, PatternStep> Proposing => new()
    {
        { PhaseName.Spec, PatternStep.Solo },
        { PhaseName.Plan, PatternStep.Solo },
        { PhaseName.Plan, PatternStep.Synthesis },
        { PhaseName.Plan, PatternStep.Revision },
    };

    [Theory]
    [MemberData(nameof(Proposing))]
    public void Spec_and_a_Run_writing_the_plan_propose(PhaseName phase, PatternStep step)
    {
        Assert.True(ProposalRules.MayPropose(phase, step));
    }

    [Theory]
    [InlineData(PhaseName.Plan, PatternStep.Panel)]
    [InlineData(PhaseName.Plan, PatternStep.Comment)]
    [InlineData(PhaseName.Triage, PatternStep.Solo)]
    [InlineData(PhaseName.Implement, PatternStep.Solo)]
    [InlineData(PhaseName.Review, PatternStep.Solo)]
    [InlineData(PhaseName.Review, PatternStep.Triage)]
    [InlineData(PhaseName.Showcase, PatternStep.Solo)]
    public void A_Planner_of_a_Panel_a_comment_and_every_other_Phase_propose_nothing(PhaseName phase, PatternStep step)
    {
        Assert.False(ProposalRules.MayPropose(phase, step));
    }

    [Fact]
    public void Decisions_and_Terms_with_what_each_needs_are_proposed()
    {
        Assert.Null(ProposalRules.ProblemWith(new Proposals([SavedFiltersInStorage with { Supersedes = 1 }], [SavedFilter with { Redefines = "Filter" }])));
        Assert.Null(ProposalRules.ProblemWith(new Proposals(Terms: [SavedFilter with { Avoid = null }])));
        Assert.True(ProposalRules.IsNone(null));
        Assert.True(ProposalRules.IsNone(new Proposals([], null)));
        Assert.False(ProposalRules.IsNone(new Proposals(Terms: [SavedFilter])));
    }

    [Fact]
    public void A_decision_has_a_title_on_one_line_and_each_of_its_parts()
    {
        Assert.Equal($"Decision 2 needs a title of 1 to {ProposalRules.LongestTitle} characters on one line.",
            ProposalRules.ProblemWith(new Proposals([SavedFiltersInStorage, SavedFiltersInStorage with { Title = "Two\nlines" }])));
        Assert.Equal($"Decision 1 needs its context, of 1 to {ProposalRules.LongestText} characters of Markdown.",
            ProposalRules.ProblemWith(new Proposals([SavedFiltersInStorage with { Context = " " }])));
        Assert.Equal($"Decision 1 needs what it decides, of 1 to {ProposalRules.LongestText} characters of Markdown.",
            ProposalRules.ProblemWith(new Proposals([SavedFiltersInStorage with { Decision = "" }])));
        Assert.Equal($"Decision 1 needs the options it considered, of 1 to {ProposalRules.LongestText} characters of Markdown.",
            ProposalRules.ProblemWith(new Proposals([SavedFiltersInStorage with { ConsideredOptions = new string('x', ProposalRules.LongestText + 1) }])));
        Assert.Equal($"Decision 1 needs its consequences, of 1 to {ProposalRules.LongestText} characters of Markdown.",
            ProposalRules.ProblemWith(new Proposals([SavedFiltersInStorage with { Consequences = " " }])));
        Assert.Equal("Decision 1 supersedes a decision by its number, from 1.",
            ProposalRules.ProblemWith(new Proposals([SavedFiltersInStorage with { Supersedes = 0 }])));
    }

    [Fact]
    public void A_Term_has_a_name_a_definition_and_a_section_and_avoids_words_on_one_line_each()
    {
        Assert.Equal($"Term 1 needs a name of 1 to {ProposalRules.LongestName} characters on one line, without `*`.",
            ProposalRules.ProblemWith(new Proposals(Terms: [SavedFilter with { Name = "**Saved**" }])));
        Assert.Equal($"Term 1 needs its definition, of 1 to {ProposalRules.LongestText} characters.",
            ProposalRules.ProblemWith(new Proposals(Terms: [SavedFilter with { Definition = " " }])));
        Assert.Equal($"Term 1 names the glossary section it belongs in, of 1 to {ProposalRules.LongestName} characters on one line.",
            ProposalRules.ProblemWith(new Proposals(Terms: [SavedFilter with { Section = "" }])));
        Assert.Equal($"Term 1 avoids at most {ProposalRules.MostAvoided} words, each of 1 to {ProposalRules.LongestName} characters on one line.",
            ProposalRules.ProblemWith(new Proposals(Terms: [SavedFilter with { Avoid = ["fine", "two\nlines"] }])));
        Assert.Equal($"Term 1 redefines an existing Term by its name, of 1 to {ProposalRules.LongestName} characters on one line.",
            ProposalRules.ProblemWith(new Proposals(Terms: [SavedFilter with { Redefines = " " }])));
    }

    [Fact]
    public void A_Run_proposes_at_most_its_limit()
    {
        var many = Enumerable.Repeat(SavedFiltersInStorage, ProposalRules.MostProposals).ToList();

        Assert.Null(ProposalRules.ProblemWith(new Proposals(many)));
        Assert.Equal($"A Run proposes at most {ProposalRules.MostProposals} decisions and Terms together; propose the ones that matter most.",
            ProposalRules.ProblemWith(new Proposals(many, [SavedFilter])));
    }

    [Fact]
    public void Proposals_are_kept_trimmed_with_each_word_to_avoid_once()
    {
        var trimmed = ProposalRules.Trimmed(new Proposals(
            [SavedFiltersInStorage with { Title = " Saved filters live in the browser's storage " }],
            [SavedFilter with { Name = " Saved filter ", Avoid = [" bookmark", "bookmark ", "preset"], Section = " Language ", Redefines = " " + "Filter" }]));

        Assert.Equal("Saved filters live in the browser's storage", trimmed.DecisionsProposed.Single().Title);
        Assert.Equal(SavedFilter with { Redefines = "Filter" }, trimmed.TermsProposed.Single() with { Avoid = SavedFilter.Avoid });
        Assert.Equal(["bookmark", "preset"], trimmed.TermsProposed.Single().Avoid!);
    }
}
