using Sofa.Knowledge.Publishing;
using static Sofa.UnitTests.Contracts.Knowledge.ProposalRulesTests;

namespace Sofa.UnitTests.Knowledge.Publishing;

public class GlossaryRulesTests
{
    private const string Glossary =
        "# The list\n\n## Language\n\n### Items\n\n**Item**:\nA thing on the list.\n_Avoid_: entry, row\n\n**Filter**:\nWhat narrows the list.\n_Avoid_: query\n\n### Views\n\n**List**:\nThe Items a User sees.\n";

    [Fact]
    public void A_Term_is_written_as_its_name_its_definition_and_the_words_to_avoid()
    {
        Assert.Equal("**Saved filter**:\nA Filter a User named to pick again.\n_Avoid_: bookmark, preset", GlossaryRules.EntryOf(SavedFilter));
        Assert.Equal("**Saved filter**:\nA Filter a User named to pick again.", GlossaryRules.EntryOf(SavedFilter with { Avoid = [] }));
    }

    [Fact]
    public void A_new_Term_goes_at_the_end_of_its_section()
    {
        var written = GlossaryRules.With(Glossary, SavedFilter with { Section = "Items" });

        Assert.Equal(
            "# The list\n\n## Language\n\n### Items\n\n**Item**:\nA thing on the list.\n_Avoid_: entry, row\n\n**Filter**:\nWhat narrows the list.\n_Avoid_: query\n\n"
            + "**Saved filter**:\nA Filter a User named to pick again.\n_Avoid_: bookmark, preset\n\n### Views\n\n**List**:\nThe Items a User sees.\n",
            written);
    }

    [Fact]
    public void A_section_holding_others_ends_where_they_do()
    {
        var written = GlossaryRules.With(Glossary, SavedFilter);

        Assert.EndsWith("**List**:\nThe Items a User sees.\n\n**Saved filter**:\nA Filter a User named to pick again.\n_Avoid_: bookmark, preset\n", written);
    }

    [Fact]
    public void A_Term_redefining_another_takes_its_place()
    {
        var written = GlossaryRules.With(Glossary, new("Filter", "What narrows the list, kept in the address.", ["query", "search"], "Items", Redefines: "filter"));

        Assert.Equal(
            "# The list\n\n## Language\n\n### Items\n\n**Item**:\nA thing on the list.\n_Avoid_: entry, row\n\n"
            + "**Filter**:\nWhat narrows the list, kept in the address.\n_Avoid_: query, search\n\n### Views\n\n**List**:\nThe Items a User sees.\n",
            written);
    }

    [Fact]
    public void A_Term_redefining_one_the_glossary_lacks_goes_at_the_end_of_its_section()
    {
        var written = GlossaryRules.With(Glossary, SavedFilter with { Section = "Views", Redefines = "Bookmark" });

        Assert.EndsWith("**List**:\nThe Items a User sees.\n\n**Saved filter**:\nA Filter a User named to pick again.\n_Avoid_: bookmark, preset\n", written);
    }

    [Fact]
    public void A_Term_of_a_section_the_glossary_lacks_goes_in_that_section_made_at_its_end()
    {
        var written = GlossaryRules.With(Glossary, SavedFilter with { Section = "Saving" });

        Assert.EndsWith("**List**:\nThe Items a User sees.\n\n### Saving\n\n**Saved filter**:\nA Filter a User named to pick again.\n_Avoid_: bookmark, preset\n", written);
    }

    [Fact]
    public void A_Term_for_a_glossary_not_there_yet_makes_it_with_its_section()
    {
        Assert.Equal("### Language\n\n**Saved filter**:\nA Filter a User named to pick again.\n_Avoid_: bookmark, preset\n", GlossaryRules.With(null, SavedFilter));
    }

    [Fact]
    public void A_glossary_with_windows_line_endings_is_written_with_plain_ones()
    {
        var written = GlossaryRules.With("### Language\r\n\r\n**Item**:\r\nA thing.\r\n", SavedFilter);

        Assert.Equal("### Language\n\n**Item**:\nA thing.\n\n**Saved filter**:\nA Filter a User named to pick again.\n_Avoid_: bookmark, preset\n", written);
    }
}
