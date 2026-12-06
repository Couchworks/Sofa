using Sofa.Code.GitHub;
using Sofa.Code.PullRequests;
using Sofa.Contracts.Code;

namespace Sofa.UnitTests.Code.PullRequests;

public class PullRequestRulesTests
{
    [Theory]
    [InlineData("DEMO-1: Add a dark mode toggle", "feature/x", "DEMO-1")]
    [InlineData("Add a dark mode toggle (demo-12)", "feature/x", "DEMO-12")]
    [InlineData("Add a dark mode toggle", "sofa/DEMO-3", "DEMO-3")]
    [InlineData("DEMO-4 and DEMO-5", "sofa/DEMO-6", "DEMO-4")]
    [InlineData("Add a toggle", "feature/x", null)]
    [InlineData("XDEMO-1 is another Project's", "main", null)]
    [InlineData("DEMO-10x", "main", null)]
    [InlineData("DEMO-0", "main", null)]
    [InlineData("Publish DEMO-4's decision: Saved filters", "sofa/knowledge/0193a1b2-0000-7000-8000-000000000001", null)]
    public void A_pull_request_names_the_Work_Item_whose_key_is_in_its_title_or_else_its_branch(
        string title, string branch, string? key)
    {
        Assert.Equal(key, PullRequestRules.WorkItemKeyIn("DEMO", title, branch));
    }

    [Theory]
    [InlineData(true, false, PullRequestState.Open)]
    [InlineData(false, true, PullRequestState.Merged)]
    [InlineData(false, false, PullRequestState.ClosedUnmerged)]
    public void A_pull_request_is_open_merged_or_closed_unmerged(bool open, bool merged, PullRequestState state)
    {
        Assert.Equal(state, PullRequestRules.StateOf(open, merged));
    }

    [Fact]
    public void Only_a_change_of_state_becomes_an_event_so_a_delivery_heard_twice_sends_one()
    {
        var pull = Kept(PullRequestState.Merged);

        Assert.IsType<PullRequestMerged>(PullRequestRules.EventForChange(PullRequestState.Open, pull));
        Assert.IsType<PullRequestMerged>(PullRequestRules.EventForChange(null, pull));
        Assert.Null(PullRequestRules.EventForChange(PullRequestState.Merged, pull));
        Assert.IsType<PullRequestOpened>(PullRequestRules.EventForChange(null, Kept(PullRequestState.Open)));
        Assert.IsType<PullRequestOpened>(PullRequestRules.EventForChange(PullRequestState.ClosedUnmerged, Kept(PullRequestState.Open)));
        Assert.IsType<PullRequestClosedUnmerged>(PullRequestRules.EventForChange(PullRequestState.Open, Kept(PullRequestState.ClosedUnmerged)));
    }

    [Theory]
    [InlineData("User", true)]
    [InlineData("Bot", false)]
    public void Only_a_person_merging_is_kept_as_its_merger_as_Sofas_App_merges_as_a_bot(string type, bool kept)
    {
        var merger = PullRequestRules.MergerOf(new AccountOnGitHub(42, type == "Bot" ? "sofa-acme[bot]" : "bo-gh", type));

        Assert.Equal(kept ? new GitHubMerger(42, "bo-gh") : null, merger);
        Assert.Null(PullRequestRules.MergerOf(null));
    }

    [Fact]
    public void A_merged_pull_request_tells_who_merged_it()
    {
        var pull = Kept(PullRequestState.Open);

        PullRequestRules.Apply(pull, new SeenPullRequest("DEMO-1", "u", "sofa/DEMO-1", "main", "main", PullRequestState.Merged, DateTimeOffset.UnixEpoch,
            MergedBy: new GitHubMerger(42, "bo-gh")), "DEMO-1");

        Assert.Equal(new PullRequestMerged(pull.AsRead, new GitHubMerger(42, "bo-gh")), PullRequestRules.EventForChange(PullRequestState.Open, pull));
    }

    [Fact]
    public void A_pull_request_reopened_is_no_longer_closed()
    {
        var pull = Kept(PullRequestState.ClosedUnmerged);
        pull.ClosedAt = DateTimeOffset.UnixEpoch;

        PullRequestRules.Apply(pull, new SeenPullRequest("DEMO-1", "u", "sofa/DEMO-1", "main", "main", PullRequestState.Open, DateTimeOffset.UnixEpoch), "DEMO-1");

        Assert.Equal((PullRequestState.Open, (DateTimeOffset?)null), (pull.State, pull.ClosedAt));
    }

    [Theory]
    [InlineData(PullRequestState.Open)]
    [InlineData(PullRequestState.ClosedUnmerged)]
    public void A_merged_pull_request_stays_merged_whatever_older_news_of_it_comes_after(PullRequestState older)
    {
        var pull = Kept(PullRequestState.Merged);
        pull.ClosedAt = DateTimeOffset.UnixEpoch;

        PullRequestRules.Apply(pull, new SeenPullRequest("DEMO-1: an older title", "u", "sofa/DEMO-1", "main", "main", older, DateTimeOffset.UnixEpoch), "DEMO-1");

        Assert.Equal((PullRequestState.Merged, (DateTimeOffset?)DateTimeOffset.UnixEpoch), (pull.State, pull.ClosedAt));
        Assert.Null(PullRequestRules.EventForChange(PullRequestState.Merged, pull));
    }

    [Theory]
    [InlineData("main", "main", true)]
    [InlineData("release", "main", false)]
    [InlineData("main", "trunk", false)]
    public void A_pull_request_goes_into_the_default_branch_only_when_its_base_is_the_Repositorys_default_branch(
        string baseBranch, string defaultBranch, bool intoDefaultBranch)
    {
        var pull = Kept(PullRequestState.Merged);

        PullRequestRules.Apply(pull, new SeenPullRequest("DEMO-1", "u", "sofa/DEMO-1", baseBranch, defaultBranch, PullRequestState.Merged, DateTimeOffset.UnixEpoch), "DEMO-1");

        Assert.Equal(intoDefaultBranch, pull.AsRead.IntoDefaultBranch);
    }

    [Fact]
    public void Only_a_change_in_whether_a_pull_request_merges_becomes_an_event_and_an_answer_still_being_worked_out_none()
    {
        var pull = Kept(PullRequestState.Open);

        Assert.IsType<PullRequestConflicting>(PullRequestRules.EventForMerging(pull, mergeable: false));
        Assert.Null(PullRequestRules.EventForMerging(pull, mergeable: false));
        Assert.Null(PullRequestRules.EventForMerging(pull, mergeable: null));
        Assert.IsType<PullRequestMergeable>(PullRequestRules.EventForMerging(pull, mergeable: true));
        Assert.Null(PullRequestRules.EventForMerging(pull, mergeable: true));
        Assert.Null(PullRequestRules.EventForMerging(Kept(PullRequestState.Open), mergeable: true));
    }

    [Fact]
    public void Whether_a_closed_pull_request_merges_says_nothing()
    {
        Assert.Null(PullRequestRules.EventForMerging(Kept(PullRequestState.Merged), mergeable: false));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(PullRequestRules.MostTimesAskedWhetherItMerges, false)]
    public void Code_asks_again_whether_it_merges_only_a_few_times(int asked, bool again)
    {
        Assert.Equal(again, PullRequestRules.AsksAgain(asked));
    }

    private static KeptPullRequest Kept(PullRequestState state) => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        ProjectKey = "DEMO",
        ConnectionId = Guid.NewGuid(),
        Repository = "acme/demo",
        Number = 7,
        WorkItemKey = "DEMO-1",
        Title = "DEMO-1: Add a dark mode toggle",
        Url = "https://github.com/acme/demo/pull/7",
        HeadBranch = "sofa/DEMO-1",
        BaseBranch = "main",
        DefaultBranch = "main",
        State = state,
        OpenedAt = DateTimeOffset.UnixEpoch,
    };
}
