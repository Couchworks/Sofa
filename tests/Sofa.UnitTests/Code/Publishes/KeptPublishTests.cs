using Sofa.Code.MergeQueue;
using Sofa.Code.Publishes;
using Sofa.Contracts.Code;

namespace Sofa.UnitTests.Code.Publishes;

public class KeptPublishTests
{
    private const string Head = "c0ffee0000000000000000000000000000000001";
    private const string Commit = "d0d0d0d000000000000000000000000000000001";
    private const string MergeCommit = "e0e0e0e000000000000000000000000000000001";
    private const string PullRequest = "https://github.com/acme/web/pull/41";

    private static readonly DateTimeOffset Now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private static readonly PublishKnowledge Publishing = new(Guid.CreateVersion7(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "acme/web", "WEB-18", Head,
        [new KnowledgeFile("docs/adr/0002-saved-filters.md", "# Saved filters\n")], "Publish WEB-18's decision: Saved filters", "Sofa Publishes it.");

    private static KeptPublish Open()
    {
        var publish = KeptPublish.Of(Publishing, Commit, Now);
        publish.Opened(41, PullRequest);
        return publish;
    }

    [Fact]
    public void A_Publish_is_committed_on_a_branch_of_its_own_named_by_its_id()
    {
        var publish = KeptPublish.Of(Publishing, Commit, Now);

        Assert.Equal($"sofa/knowledge/{Publishing.PublishId}", publish.Branch);
        Assert.Equal((PublishState.Committed, "acme/web", Head, Commit, Publishing.ConnectionId),
            (publish.State, publish.Repository, publish.FromHead, publish.Commit, publish.ConnectionId));
        Assert.True(PublishRules.IsAPublishBranch(publish.Branch));
        Assert.False(PublishRules.IsAPublishBranch("sofa/WEB-18"));
    }

    [Fact]
    public void Its_pull_request_queues_to_merge_at_its_commit_while_the_main_branch_is_at_the_head_it_was_written_from()
    {
        var publish = Open();

        var queued = publish.ToMerge("main", Now);

        Assert.Equal((PublishState.Open, 41L, PullRequest), (publish.State, publish.Number, publish.Url));
        Assert.Equal((publish.Id, "main", Commit, Head, 41L, "WEB-18", publish.ProjectId),
            (queued.PublishId, queued.IntoBranch, queued.ExpectedHead, queued.MainBranchAt, queued.Number, queued.WorkItemKey, queued.ProjectId));
        Assert.Equal(new PublishAnswer(publish.Id, publish.WorkspaceId, PublishOutcome.Opened, PullRequest), publish.OpenedAnswer);
    }

    [Fact]
    public void Merged_through_the_queue_it_tells_Knowledge_once()
    {
        var publish = Open();

        var merged = publish.Conclude(MergeOutcome.Merged, "", MergeCommit);
        var again = publish.MergedOnGitHub(MergeCommit);

        Assert.Equal(new PublishAnswer(publish.Id, publish.WorkspaceId, PublishOutcome.Merged, PullRequest, MergeCommit), merged);
        Assert.Null(again);
        Assert.Equal(PublishState.Merged, publish.State);
    }

    [Fact]
    public void A_main_branch_moved_before_its_merge_withdraws_it()
    {
        var publish = Open();

        var withdrawn = publish.Conclude(MergeOutcome.MainBranchMoved, "The main branch moved.", null);

        Assert.Equal(new PublishAnswer(publish.Id, publish.WorkspaceId, PublishOutcome.MainBranchMoved, PullRequest, Why: "The main branch moved."), withdrawn);
        Assert.Equal(PublishState.Withdrawn, publish.State);
        Assert.Null(publish.MergedOnGitHub(MergeCommit));
    }

    [Theory]
    [InlineData(MergeOutcome.NotMerged)]
    [InlineData(MergeOutcome.Conflicting)]
    [InlineData(MergeOutcome.HeadMoved)]
    public void A_merge_GitHub_refuses_leaves_it_to_a_Users_merge_on_GitHub(MergeOutcome outcome)
    {
        var publish = Open();

        var refused = publish.Conclude(outcome, "GitHub answered 405: a review is required.", null);
        var mergedByAUser = publish.MergedOnGitHub(MergeCommit);

        Assert.Equal(new PublishAnswer(publish.Id, publish.WorkspaceId, PublishOutcome.MergeRefused, PullRequest,
            Why: "GitHub answered 405: a review is required."), refused);
        Assert.Equal(new PublishAnswer(publish.Id, publish.WorkspaceId, PublishOutcome.Merged, PullRequest, MergeCommit), mergedByAUser);
        Assert.Equal(PublishState.Merged, publish.State);
    }
}
