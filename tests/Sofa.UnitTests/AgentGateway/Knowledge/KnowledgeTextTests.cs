using Sofa.AgentGateway.Knowledge;
using Sofa.Contracts.Knowledge;

namespace Sofa.UnitTests.AgentGateway.Knowledge;

public class KnowledgeTextTests
{
    private const string Head = "4f1c2b3a4f1c2b3a4f1c2b3a4f1c2b3a4f1c2b3a";

    [Fact]
    public void The_glossary_reads_as_it_is_in_its_file_saying_where_it_comes_from()
    {
        var text = KnowledgeText.Of(new GlossaryRead("acme/web", "CONTEXT.md", Head, "**Item**:\nA thing on the list.\n"));

        Assert.StartsWith("The glossary, CONTEXT.md of acme/web at the main branch's head (4f1c2b3):", text);
        Assert.EndsWith("**Item**:\nA thing on the list.\n", text);
    }

    [Fact]
    public void A_glossary_file_missing_from_the_Repository_says_the_Project_has_no_Terms_yet()
    {
        Assert.Equal("The glossary file CONTEXT.md isn't in acme/web at the main branch's head (4f1c2b3): the Project has no Terms yet.",
            KnowledgeText.Of(new GlossaryRead("acme/web", "CONTEXT.md", Head, null)));
    }

    [Fact]
    public void The_decisions_are_listed_by_number_and_title_marking_those_superseded()
    {
        var text = KnowledgeText.Of(new DecisionsRead("acme/web", "docs/adr/", Head,
        [
            new DecisionSummary(1, "The list keeps its filters in the address", true, "docs/adr/0001-the-list.md"),
            new DecisionSummary(2, "Saved filters live in the browser's storage", false, "docs/adr/0002-saved-filters.md"),
        ]));

        Assert.Contains("- 0001: The list keeps its filters in the address (superseded)\n- 0002: Saved filters live in the browser's storage", text);
        Assert.StartsWith("The decisions in docs/adr/ of acme/web at the main branch's head (4f1c2b3):", text);
        Assert.EndsWith("Read one with read_decision and its number.", text);
    }

    [Fact]
    public void No_decisions_says_none_are_decided_yet()
    {
        Assert.Equal("No decisions are in docs/adr/ of acme/web at the main branch's head (4f1c2b3) yet.",
            KnowledgeText.Of(new DecisionsRead("acme/web", "docs/adr/", Head, [])));
    }

    [Fact]
    public void A_decision_reads_as_its_file()
    {
        var text = KnowledgeText.Of(new DecisionRead("acme/web", "docs/adr/0001-the-list.md", Head, 1, "# The list keeps its filters in the address\n"));

        Assert.Equal("Decision 0001, docs/adr/0001-the-list.md of acme/web at the main branch's head (4f1c2b3):\n\n# The list keeps its filters in the address\n", text);
    }
}
