using Sofa.Code.GitHub;
using Sofa.Code.Previews;

namespace Sofa.UnitTests.Code.GitHub;

public class GitHubPayloadsTests
{
    [Fact]
    public void A_pull_request_payload_gives_its_title_branches_and_whether_it_merged()
    {
        var changed = GitHubPayloads.ReadPullRequest("""
            {"action":"closed","number":7,"pull_request":{"number":7,"title":"DEMO-1: Toggle","html_url":"https://github.com/acme/demo/pull/7",
             "state":"closed","merged":true,"head":{"ref":"sofa/DEMO-1"},"base":{"ref":"main"},
             "created_at":"2026-11-27T09:00:00Z","closed_at":"2026-11-27T10:00:00Z","merged_at":"2026-11-27T10:00:00Z"},
             "repository":{"full_name":"acme/demo","default_branch":"trunk"}}
            """, DateTimeOffset.UnixEpoch)!;

        Assert.Equal(("closed", "acme/demo", 7L, "DEMO-1: Toggle", "sofa/DEMO-1", "main", "trunk"),
            (changed.Action, changed.Repository, changed.Number, changed.Title, changed.HeadBranch, changed.BaseBranch, changed.DefaultBranch));
        Assert.Equal((false, true), (changed.Open, changed.Merged));
        Assert.Equal(new DateTimeOffset(2026, 11, 27, 10, 0, 0, TimeSpan.Zero), changed.At);
    }

    [Fact]
    public void A_push_payload_gives_its_ref_commits_and_who_pushed()
    {
        var pushed = GitHubPayloads.ReadPush("""
            {"ref":"refs/heads/main","before":"aaa","after":"bbb","created":false,"deleted":false,
             "repository":{"full_name":"acme/demo","default_branch":"main"},"pusher":{"name":"sofa-acme[bot]"},"sender":{"login":"sofa-acme[bot]","type":"Bot"}}
            """)!;

        Assert.Equal(new Pushed("acme/demo", "refs/heads/main", "aaa", "bbb", false, false, "sofa-acme[bot]", "main"), pushed);
        Assert.True(pushed.ToItsDefaultBranch);
    }

    [Fact]
    public void A_deployment_status_payload_gives_its_commit_environment_state_and_addresses()
    {
        var seen = GitHubPayloads.ReadDeploymentStatus("""
            {"action":"created","deployment_status":{"id":91,"state":"success","environment":"preview",
             "environment_url":"https://abc.web.pages.dev","log_url":"https://dash.cloudflare.com/log","description":"Cloudflare Pages",
             "created_at":"2026-12-04T10:00:00Z"},
             "deployment":{"id":12,"sha":"1111111111111111111111111111111111111111","ref":"sofa/WEB-1","environment":"Preview"},
             "repository":{"full_name":"couchworks/web","default_branch":"main"}}
            """)!;

        Assert.Equal(new DeploymentStatusSeen("couchworks/web", "preview", "1111111111111111111111111111111111111111", 91, "success",
            "https://abc.web.pages.dev", "https://dash.cloudflare.com/log", "Cloudflare Pages", new DateTimeOffset(2026, 12, 4, 10, 0, 0, TimeSpan.Zero)), seen);
    }

    [Fact]
    public void A_deployment_status_naming_no_environment_or_log_takes_its_deployments_environment_and_its_target()
    {
        var seen = GitHubPayloads.ReadDeploymentStatus("""
            {"deployment_status":{"id":92,"state":"failure","target_url":"https://ci.example/run/1"},
             "deployment":{"id":12,"sha":"1111111111111111111111111111111111111111","environment":"preview"},
             "repository":{"full_name":"couchworks/web"}}
            """)!;

        Assert.Equal(("preview", "https://ci.example/run/1", (string?)null), (seen.Environment, seen.LogUrl, seen.Address));
    }

    [Fact]
    public void A_payload_that_is_not_what_it_should_be_gives_nothing()
    {
        Assert.Null(GitHubPayloads.ReadPullRequest("{}", DateTimeOffset.UnixEpoch));
        Assert.Null(GitHubPayloads.ReadPush("not json"));
        Assert.Null(GitHubPayloads.ReadDeploymentStatus("{}"));
    }
}
