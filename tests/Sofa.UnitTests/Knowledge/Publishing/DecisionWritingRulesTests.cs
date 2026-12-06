using Sofa.Knowledge.Publishing;
using static Sofa.UnitTests.Contracts.Knowledge.ProposalRulesTests;

namespace Sofa.UnitTests.Knowledge.Publishing;

public class DecisionWritingRulesTests
{
    [Theory]
    [InlineData("Saved filters live in the browser's storage", "saved-filters-live-in-the-browsers-storage")]
    [InlineData("  A saved filter is named by the User!  ", "a-saved-filter-is-named-by-the-user")]
    [InlineData("Knowledge writes the files, and Code Publishes them", "knowledge-writes-the-files-and-code-publishes-them")]
    [InlineData("Café — 2 ways", "caf-2-ways")]
    public void A_decisions_file_is_named_from_its_title_in_lower_case_words_joined_by_dashes(string title, string slug)
    {
        Assert.Equal(slug, DecisionWritingRules.SlugOf(title));
    }

    [Fact]
    public void A_decisions_file_name_carries_its_number_in_four_digits()
    {
        Assert.Equal("docs/adr/0002-saved-filters-live-in-the-browsers-storage.md", DecisionWritingRules.PathOf("docs/adr/", 2, SavedFiltersInStorage));
        Assert.Equal("decisions/0103-saved-filters-live-in-the-browsers-storage.md", DecisionWritingRules.PathOf("decisions/", 103, SavedFiltersInStorage));
    }

    [Fact]
    public void A_decision_is_written_in_Sofas_shape_its_title_a_heading_then_its_context_and_decision_then_its_options_and_consequences()
    {
        Assert.Equal(
            """
            # Saved filters live in the browser's storage

            A User saves a filter to pick it again.

            Keep saved filters in local storage.

            ## Considered Options

            - A table of saved filters on the server

            ## Consequences

            - A saved filter stays on its device

            """.ReplaceLineEndings("\n"),
            DecisionWritingRules.TextOf(SavedFiltersInStorage));
    }

    [Fact]
    public void A_superseded_decision_says_by_which_under_its_title()
    {
        var superseded = DecisionWritingRules.Superseded("# The list keeps its filters in the address\n\nA filter is part of the address.\n", 2);

        Assert.Equal("# The list keeps its filters in the address\n\nSuperseded by ADR 0002.\n\nA filter is part of the address.\n", superseded);
    }

    [Fact]
    public void A_decision_superseded_again_names_only_the_latest()
    {
        var superseded = DecisionWritingRules.Superseded("# The list\n\nSuperseded by ADR 0002.\n\nA filter is part of the address.\n", 5);

        Assert.Equal("# The list\n\nSuperseded by ADR 0005.\n\nA filter is part of the address.\n", superseded);
    }

    [Fact]
    public void A_superseded_decision_without_a_title_says_so_first()
    {
        Assert.Equal("Superseded by ADR 0003.\n\nA filter is part of the address.\n",
            DecisionWritingRules.Superseded("A filter is part of the address.\n", 3));
    }
}
