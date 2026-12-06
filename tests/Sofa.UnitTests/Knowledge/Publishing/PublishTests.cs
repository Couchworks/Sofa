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

public class PublishTests
{
    private const string Head = "c0ffee0000000000000000000000000000000001";
    private const string PullRequest = "https://github.com/acme/web/pull/41";
    private const string MergeCommit = "e0e0e0e000000000000000000000000000000001";

    private static readonly DateTimeOffset Now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Later = Now.AddMinutes(3);
    private static readonly Guid Ada = Guid.NewGuid();

    private static readonly KeptBinding Binding = new()
    {
        ProjectId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectKey = "WEB", Keeps = true, ConnectionId = Guid.NewGuid(),
        Repository = "acme/web", DecisionsFolder = "docs/adr/", GlossaryFile = "CONTEXT.md",
    };

    private static readonly KnowledgeOnGitHub AtTheHead = new(Head, Read: true, null, [new DecisionFile("0001-the-list.md", "# The list\n")]);

    private static List<KeptProposal> Accepted()
    {
        var proposals = KeptProposal.AllOf(new RunEnded(Guid.NewGuid(), Binding.WorkspaceId, Guid.NewGuid(), PhaseName.Spec, RunState.Finished, null, null, null,
            "specified", null, ProjectId: Binding.ProjectId, WorkItemKey: "WEB-18", Proposals: new([SavedFiltersInStorage], [SavedFilter])), Now);
        foreach (var proposal in proposals)
        {
            proposal.Accept(Ada, Now, null, null);
        }

        return [.. proposals];
    }

    private static (Publish Publish, List<KeptProposal> Proposals, PublishKnowledge Sent) Sent()
    {
        var proposals = Accepted();
        var publish = Publish.Of(proposals, Now);
        var sent = publish.Write(Binding, AtTheHead, proposals);
        return (publish, proposals, sent);
    }

    [Fact]
    public void Proposals_accepted_together_are_one_Publish_of_their_Work_Item_waiting_to_be_written()
    {
        var proposals = Accepted();

        var publish = Publish.Of(proposals, Now);

        Assert.Equal((Binding.WorkspaceId, Binding.ProjectId, proposals[0].WorkItemId, "WEB-18", PublishState.Writing, Now),
            (publish.WorkspaceId, publish.ProjectId, publish.WorkItemId, publish.WorkItemKey, publish.State, publish.StartedAt));
        Assert.Equal(proposals.Select(p => p.Id), publish.ProposalIds);
        Assert.All(proposals, p => Assert.Equal(publish.Id, p.PublishId));
    }

    [Fact]
    public void Writing_a_Publish_sends_Code_its_files_written_from_the_head_with_a_title_and_body()
    {
        var (publish, proposals, sent) = Sent();

        var written = PublishRules.Write(Binding, AtTheHead, proposals);
        Assert.Equal(
            new PublishKnowledge(publish.Id, Binding.WorkspaceId, Binding.ProjectId, Binding.ConnectionId, "acme/web", "WEB-18", Head, written.Files,
                PublishRules.TitleOf("WEB-18", proposals), PublishRules.BodyOf("WEB-18", proposals, written.Paths, Head)),
            sent with { Files = written.Files });
        Assert.Equal(written.Files, sent.Files);
        Assert.Equal((PublishState.Sent, Head), (publish.State, publish.FromHead));
        Assert.Equal(written.Paths, publish.Paths);
    }

    [Fact]
    public void Its_pull_request_opened_names_it_on_each_proposal_still_accepted()
    {
        var (publish, proposals, _) = Sent();

        publish.Opened(PullRequest, proposals);

        Assert.Equal((PublishState.Open, PullRequest), (publish.State, publish.PullRequestUrl));
        Assert.All(proposals, p => Assert.Equal((ProposalState.Accepted, PullRequest), (p.State, p.PullRequestUrl)));
    }

    [Fact]
    public void Merged_its_proposals_are_Published_once_and_its_Work_Item_hears_each_with_a_link_to_its_file()
    {
        var (publish, proposals, _) = Sent();
        publish.Opened(PullRequest, proposals);

        var published = publish.Merged(PullRequest, MergeCommit, proposals, Later);
        var again = publish.Merged(PullRequest, MergeCommit, proposals, Later);

        Assert.Equal((PublishState.Merged, Later), (publish.State, publish.ConcludedAt));
        Assert.All(proposals, p => Assert.Equal((ProposalState.Published, PullRequest), (p.State, p.PullRequestUrl)));
        Assert.NotNull(published);
        Assert.Equal((publish.Id, Binding.WorkspaceId, proposals[0].WorkItemId, "WEB-18", PullRequest),
            (published.PublishId, published.WorkspaceId, published.WorkItemId, published.WorkItemKey, published.PullRequestUrl));
        Assert.Equal(
        [
            new PublishedProposal("Decision: Saved filters live in the browser's storage", "docs/adr/0002-saved-filters-live-in-the-browsers-storage.md",
                $"https://github.com/acme/web/blob/{MergeCommit}/docs/adr/0002-saved-filters-live-in-the-browsers-storage.md"),
            new PublishedProposal("Term: Saved filter", "CONTEXT.md", $"https://github.com/acme/web/blob/{MergeCommit}/CONTEXT.md"),
        ], published.Proposals);
        Assert.Null(again);
    }

    [Fact]
    public void A_refused_merge_waits_for_the_Admins_once_until_a_User_merges_it()
    {
        var (publish, proposals, _) = Sent();
        publish.Opened(PullRequest, proposals);

        var awaits = publish.Refused("GitHub answered 405: a review is required.", PullRequest, "WEB", Later);
        var again = publish.Refused("GitHub answered 405: a review is required.", PullRequest, "WEB", Later.AddMinutes(1));

        Assert.Equal(new PublishAwaitsAdmin(publish.Id, Binding.WorkspaceId, Binding.ProjectId, "WEB", "WEB-18",
            "Publish WEB-18's 2 decisions and Terms", "GitHub answered 405: a review is required.", PullRequest, Later), awaits);
        Assert.Null(again);
        Assert.Equal(PublishState.Refused, publish.State);
        Assert.All(proposals, p => Assert.Equal(ProposalState.Accepted, p.State));
        Assert.Null(publish.LeavingTheAdmins(Later));
        Assert.NotNull(publish.Merged(PullRequest, MergeCommit, proposals, Later));
        Assert.Equal(new PublishNoLongerAwaitsAdmin(publish.Id, Binding.WorkspaceId, Later), publish.LeavingTheAdmins(Later));
    }

    [Fact]
    public void A_refusal_heard_before_its_pull_request_opened_still_names_it()
    {
        var (publish, _, _) = Sent();

        var awaits = publish.Refused("GitHub answered 405: a review is required.", PullRequest, "WEB", Later);

        Assert.Equal((PullRequest, PullRequest), (awaits?.PullRequestUrl, publish.PullRequestUrl));
    }

    [Fact]
    public void A_main_branch_moved_before_the_merge_withdraws_it_for_a_Publish_of_the_same_proposals_written_again()
    {
        var (publish, proposals, _) = Sent();
        publish.Opened(PullRequest, proposals);

        var again = publish.Withdraw(proposals, Later);

        Assert.Equal((PublishState.Withdrawn, Later), (publish.State, publish.ConcludedAt));
        Assert.Equal((PublishState.Writing, publish.Id, (string?)null), (again.State, again.Replaces, again.PullRequestUrl));
        Assert.Equal(publish.ProposalIds, again.ProposalIds);
        Assert.All(proposals, p => Assert.Equal((again.Id, ProposalState.Accepted), (p.PublishId, p.State)));
        Assert.Null(publish.Merged(PullRequest, MergeCommit, proposals, Later));
    }
}
