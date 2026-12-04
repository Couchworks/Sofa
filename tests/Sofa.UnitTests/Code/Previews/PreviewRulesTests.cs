using Sofa.Code.Previews;
using Sofa.Code.PullRequests;
using Sofa.Contracts.Code;

namespace Sofa.UnitTests.Code.Previews;

public class PreviewRulesTests
{
    private const string Head = "1111111111111111111111111111111111111111";
    private const string OlderCommit = "2222222222222222222222222222222222222222";

    [Fact]
    public void A_status_newer_than_the_one_kept_for_its_commit_replaces_it_and_an_older_or_the_same_one_does_not()
    {
        var kept = PreviewRules.Keep(null, Seen("in_progress", statusId: 10));

        Assert.True(PreviewRules.IsNewerThanKept(kept, Seen("success", statusId: 11)));
        Assert.False(PreviewRules.IsNewerThanKept(kept, Seen("success", statusId: 10)));
        Assert.False(PreviewRules.IsNewerThanKept(kept, Seen("failure", statusId: 9)));
        Assert.True(PreviewRules.IsNewerThanKept(null, Seen("success", statusId: 1)));

        var replaced = PreviewRules.Keep(kept, Seen("success", statusId: 11, address: "https://sofa-web-1.web.pages.dev"));

        Assert.Same(kept, replaced);
        Assert.Equal(("success", 11L, "https://sofa-web-1.web.pages.dev"), (replaced.State, replaced.StatusId, replaced.Address));
    }

    [Fact]
    public void A_success_with_an_address_for_the_head_of_a_followed_pull_request_is_its_Preview_ready()
    {
        var status = PreviewRules.Keep(null, Seen("success", address: "https://sofa-web-1.web.pages.dev"));

        var told = PreviewRules.EventFor(status, Followed(), "preview");

        Assert.Equal(new PreviewReady(Followed().WorkspaceId, Followed().ProjectId, "WEB", "WEB-1", Head, "https://sofa-web-1.web.pages.dev"), told);
    }

    [Theory]
    [InlineData("failure")]
    [InlineData("error")]
    public void A_failure_or_an_error_for_the_head_is_its_Preview_failed_with_the_description_and_the_log(string state)
    {
        var status = PreviewRules.Keep(null, Seen(state, description: "Build failed", logUrl: "https://dash.cloudflare.com/log"));

        var told = Assert.IsType<PreviewFailed>(PreviewRules.EventFor(status, Followed(), "preview"));

        Assert.Equal((Head, "Build failed", "https://dash.cloudflare.com/log"), (told.Commit, told.Description, told.LogUrl));
    }

    [Fact]
    public void A_success_naming_no_address_is_a_Preview_failed_as_there_is_nothing_to_open()
    {
        var told = Assert.IsType<PreviewFailed>(PreviewRules.EventFor(PreviewRules.Keep(null, Seen("success")), Followed(), "preview"));

        Assert.Equal("The deployment succeeded without naming the Preview's address.", told.Description);
    }

    [Theory]
    [InlineData("pending")]
    [InlineData("queued")]
    [InlineData("in_progress")]
    public void A_deployment_still_under_way_tells_nothing(string state)
    {
        Assert.Null(PreviewRules.EventFor(PreviewRules.Keep(null, Seen(state, address: "https://x.pages.dev")), Followed(), "preview"));
    }

    [Fact]
    public void A_status_for_a_commit_other_than_the_head_or_another_environment_tells_nothing()
    {
        var older = PreviewRules.Keep(null, Seen("success", commit: OlderCommit, address: "https://old.pages.dev"));
        var elsewhere = PreviewRules.Keep(null, Seen("success", environment: "production", address: "https://web.pages.dev"));

        Assert.Null(PreviewRules.EventFor(older, Followed(), "preview"));
        Assert.Null(PreviewRules.EventFor(elsewhere, Followed(), "preview"));
        Assert.NotNull(PreviewRules.EventFor(PreviewRules.Keep(null, Seen("success", environment: "Preview", address: "https://x.pages.dev")), Followed(), "preview"));
    }

    [Fact]
    public void Only_an_open_pull_request_into_the_default_branch_with_a_known_head_has_its_Preview_followed()
    {
        var child = Followed();
        child.BaseBranch = "sofa/WEB-1";
        var merged = Followed();
        merged.State = PullRequestState.Merged;
        var headUnknown = Followed();
        headUnknown.HeadSha = null;

        Assert.True(PreviewRules.Follows(Followed()));
        Assert.False(PreviewRules.Follows(child));
        Assert.False(PreviewRules.Follows(merged));
        Assert.False(PreviewRules.Follows(headUnknown));
    }

    [Fact]
    public void Code_reads_a_heads_deployments_from_GitHub_once_and_again_only_for_a_new_head()
    {
        var pull = Followed();

        Assert.True(PreviewRules.ReadsDeploymentsOf(pull));
        PreviewRules.ReadingDeploymentsOf(pull);
        Assert.False(PreviewRules.ReadsDeploymentsOf(pull));
        pull.HeadSha = OlderCommit;
        Assert.True(PreviewRules.ReadsDeploymentsOf(pull));
    }

    private static DeploymentStatusSeen Seen(
        string state, long statusId = 1, string commit = Head, string environment = "preview",
        string? address = null, string? description = null, string? logUrl = null) =>
        new("couchworks/web", environment, commit, statusId, state, address, logUrl, description, DateTimeOffset.UnixEpoch);

    private static readonly Guid WorkspaceId = Guid.Parse("01234567-0000-0000-0000-000000000001");
    private static readonly Guid ProjectId = Guid.Parse("01234567-0000-0000-0000-000000000002");

    [Fact]
    public void Code_tells_Flow_the_head_of_a_followed_pull_request_and_of_no_other()
    {
        var followed = Followed();
        var child = Followed();
        child.BaseBranch = "sofa/WEB-1";

        Assert.Equal(new PullRequestHeadSeen(WorkspaceId, ProjectId, "WEB", "WEB-1", Head), PreviewRules.HeadSeen(followed));
        Assert.Null(PreviewRules.HeadSeen(child));
    }

    private static KeptPullRequest Followed() => new()
    {
        Id = Guid.Parse("01234567-0000-0000-0000-000000000003"),
        WorkspaceId = WorkspaceId,
        ProjectId = ProjectId,
        ProjectKey = "WEB",
        ConnectionId = Guid.Parse("01234567-0000-0000-0000-000000000004"),
        Repository = "couchworks/web",
        Number = 7,
        WorkItemKey = "WEB-1",
        Title = "WEB-1: Add a theme switch",
        Url = "https://github.com/couchworks/web/pull/7",
        HeadBranch = "sofa/WEB-1",
        BaseBranch = "main",
        DefaultBranch = "main",
        State = PullRequestState.Open,
        OpenedAt = DateTimeOffset.UnixEpoch,
        HeadSha = Head,
    };
}
