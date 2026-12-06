using Sofa.Contracts.Knowledge;
using Sofa.Knowledge.Reading;

namespace Sofa.UnitTests.Knowledge.Reading;

public class DecisionRulesTests
{
    [Theory]
    [InlineData("0001-the-list-keeps-its-filters-in-the-address.md", 1)]
    [InlineData("0092-runs-read-knowledge.md", 92)]
    [InlineData("0012-Services.MD", 12)]
    public void A_decision_is_numbered_by_its_file_name(string name, int number)
    {
        Assert.Equal(number, DecisionRules.NumberOf(name));
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData("template.md")]
    [InlineData("0001-the-list.txt")]
    [InlineData("1-the-list.md")]
    public void A_file_not_named_as_a_decision_is_none(string name)
    {
        Assert.Null(DecisionRules.NumberOf(name));
    }

    [Fact]
    public void A_decisions_title_is_its_first_heading()
    {
        Assert.Equal("The list keeps its filters in the address",
            DecisionRules.TitleOf("0001-the-list.md", "\n# The list keeps its filters in the address\n\nA filter is part of the address.\n\n## Considered Options\n"));
    }

    [Fact]
    public void A_decision_without_a_heading_is_titled_by_its_file_name()
    {
        Assert.Equal("0001-the-list", DecisionRules.TitleOf("0001-the-list.md", "A filter is part of the address."));
    }

    [Fact]
    public void A_decision_saying_it_is_superseded_is_superseded()
    {
        Assert.True(DecisionRules.IsSuperseded("# The list\n\nSuperseded by ADR 0007.\n\nA filter is part of the address."));
        Assert.False(DecisionRules.IsSuperseded("# The list\n\nA filter that was superseded by a search stays in the address."));
    }

    [Fact]
    public void The_decisions_are_listed_by_number_leaving_out_files_that_are_none()
    {
        var listed = DecisionRules.Summaries("docs/adr/",
        [
            new DecisionFile("0002-saved-filters.md", "# Saved filters live in the browser's storage\n"),
            new DecisionFile("README.md", "# Decisions\n"),
            new DecisionFile("0001-the-list.md", "# The list keeps its filters in the address\n\nSuperseded by ADR 0002.\n"),
        ]);

        Assert.Equal(
        [
            new DecisionSummary(1, "The list keeps its filters in the address", true, "docs/adr/0001-the-list.md"),
            new DecisionSummary(2, "Saved filters live in the browser's storage", false, "docs/adr/0002-saved-filters.md"),
        ], listed);
    }
}
