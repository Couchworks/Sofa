using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;
using Sofa.Knowledge.Bindings;
using Sofa.Knowledge.GitHub;
using Sofa.Knowledge.Proposals;
using Sofa.Knowledge.Publishing;
using Sofa.Knowledge.Reading;
using static Sofa.UnitTests.Contracts.Knowledge.ProposalRulesTests;

namespace Sofa.UnitTests.Knowledge.Publishing;

public class PublishRulesTests
{
    private const string Head = "c0ffee0000000000000000000000000000000001";
    private const string TheList = "# The list keeps its filters in the address\n\nA filter is part of the address.\n";
    private const string Glossary = "## Language\n\n**Filter**:\nWhat narrows the list.\n_Avoid_: query\n";

    private static readonly DateTimeOffset Now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    internal static readonly KeptBinding Binding = new()
    {
        ProjectId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectKey = "WEB", Keeps = true, ConnectionId = Guid.NewGuid(), Repository = "acme/web",
        DecisionsFolder = "docs/adr/", GlossaryFile = "CONTEXT.md",
    };

    internal static readonly KnowledgeOnGitHub Seeded = new(Head, Read: true, Glossary,
    [
        new DecisionFile("0001-the-list-keeps-its-filters-in-the-address.md", TheList),
        new DecisionFile("README.md", "# Decisions\n"),
    ]);

    internal static List<KeptProposal> Proposed(IReadOnlyList<ProposedDecision> decisions, IReadOnlyList<ProposedTerm>? terms = null) =>
    [
        .. KeptProposal.AllOf(new RunEnded(Guid.NewGuid(), Binding.WorkspaceId, Guid.NewGuid(), PhaseName.Plan, RunState.Finished, null, null, null, "planned", null,
            ProjectId: Binding.ProjectId, WorkItemKey: "WEB-18", Proposals: new(decisions, terms)), Now),
    ];

    [Fact]
    public void Decisions_are_numbered_from_the_highest_at_the_head_in_the_order_proposed()
    {
        var proposals = Proposed([SavedFiltersInStorage, SavedFiltersInStorage with { Title = "A saved filter is named by the User" }]);

        var written = PublishRules.Write(Binding, Seeded, proposals);

        Assert.Equal(
        [
            "docs/adr/0002-saved-filters-live-in-the-browsers-storage.md",
            "docs/adr/0003-a-saved-filter-is-named-by-the-user.md",
        ], written.Files.Select(f => f.Path));
        Assert.Equal([(proposals[0].Id, written.Files[0].Path), (proposals[1].Id, written.Files[1].Path)],
            written.Paths.Select(p => (p.ProposalId, p.Path)));
        Assert.Equal(DecisionWritingRules.TextOf(SavedFiltersInStorage), written.Files[0].Content);
    }

    [Fact]
    public void A_folder_with_no_decisions_yet_starts_at_one()
    {
        var written = PublishRules.Write(Binding, Seeded with { Decisions = [], Glossary = null }, Proposed([SavedFiltersInStorage]));

        Assert.Equal("docs/adr/0001-saved-filters-live-in-the-browsers-storage.md", Assert.Single(written.Files).Path);
    }

    [Fact]
    public void A_decision_superseding_another_rewrites_that_one_too()
    {
        var written = PublishRules.Write(Binding, Seeded, Proposed([SavedFiltersInStorage with { Supersedes = 1 }]));

        Assert.Equal(
            [
                new KnowledgeFile("docs/adr/0002-saved-filters-live-in-the-browsers-storage.md", DecisionWritingRules.TextOf(SavedFiltersInStorage with { Supersedes = 1 })),
                new KnowledgeFile("docs/adr/0001-the-list-keeps-its-filters-in-the-address.md", DecisionWritingRules.Superseded(TheList, 2)),
            ],
            written.Files);
    }

    [Fact]
    public void A_decision_superseding_one_not_at_the_head_changes_nothing_else()
    {
        var written = PublishRules.Write(Binding, Seeded, Proposed([SavedFiltersInStorage with { Supersedes = 7 }]));

        Assert.Single(written.Files);
    }

    [Fact]
    public void Terms_are_written_into_one_glossary_file_each_in_turn()
    {
        var proposals = Proposed([], [SavedFilter, new ProposedTerm("Filter", "What narrows the list, kept in the address.", null, "Language", "Filter")]);

        var written = PublishRules.Write(Binding, Seeded, proposals);

        var glossary = Assert.Single(written.Files);
        Assert.Equal(("CONTEXT.md", GlossaryRules.With(GlossaryRules.With(Glossary, SavedFilter), proposals[1].Term!)), (glossary.Path, glossary.Content));
        Assert.Equal([(proposals[0].Id, "CONTEXT.md"), (proposals[1].Id, "CONTEXT.md")], written.Paths.Select(p => (p.ProposalId, p.Path)));
    }

    [Fact]
    public void A_Publish_is_titled_by_its_Work_Item_and_what_it_Publishes()
    {
        var one = Proposed([SavedFiltersInStorage]);
        var three = Proposed([SavedFiltersInStorage], [SavedFilter, SavedFilter with { Name = "Pick" }]);

        Assert.Equal("Publish WEB-18's decision: Saved filters live in the browser's storage", PublishRules.TitleOf("WEB-18", one));
        Assert.Equal("Publish WEB-18's 3 decisions and Terms", PublishRules.TitleOf("WEB-18", three));
    }

    [Fact]
    public void A_Publishs_body_names_each_proposal_with_its_file_and_the_head_it_was_written_from()
    {
        var proposals = Proposed([SavedFiltersInStorage], [SavedFilter]);
        var written = PublishRules.Write(Binding, Seeded, proposals);

        var body = PublishRules.BodyOf("WEB-18", proposals, written.Paths, Head);

        Assert.Equal(
            """
            Sofa Publishes what was accepted of WEB-18's proposals into the Project's Knowledge:

            - Decision: Saved filters live in the browser's storage, in `docs/adr/0002-saved-filters-live-in-the-browsers-storage.md`
            - Term: Saved filter, in `CONTEXT.md`

            Written from the main branch at c0ffee0. Sofa merges it through its merge queue, or writes it again if the main branch moves first.
            """.ReplaceLineEndings("\n"),
            body);
    }

    [Fact]
    public void A_Published_file_is_linked_at_the_merge_commit_beside_its_pull_request()
    {
        Assert.Equal("https://github.com/acme/web/blob/e0e0e0e/docs/adr/0002-saved-filters.md",
            PublishRules.LinkOf("https://github.com/acme/web/pull/41", "e0e0e0e", "docs/adr/0002-saved-filters.md"));
    }
}
