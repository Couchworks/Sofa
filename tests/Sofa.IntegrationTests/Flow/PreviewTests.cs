using System.Net.Http.Json;
using System.Text.Json;
using Sofa.Contracts;

namespace Sofa.IntegrationTests.Flow;

public class PreviewTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;

    private readonly TestFlows _flows = new(sofa);
    private readonly TestRuns _runs = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_success_for_the_head_of_a_roots_pull_request_shows_its_Preview_on_its_page_and_in_the_list_and_one_for_an_older_commit_does_not()
    {
        var olderCommit = new string('3', 40);
        var head = new string('4', 40);
        var (ines, project) = await RootAwaitingItsPreviewAsync(FakeGitHub.Ines, "PREV", "sofa-prev", 910);
        var olderFollowed = CodeFollowsAsync(olderCommit);
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 911, "opened", "PREV-1: Add a theme switch", "sofa/PREV-1", headSha: olderCommit);
        await olderFollowed;
        var headFollowed = CodeFollowsAsync(head);
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 911, "synchronize", "PREV-1: Add a theme switch", "sofa/PREV-1", headSha: head);
        await headFollowed;

        var olderKept = ServiceLogs.LoggedAsync(sofa, SofaServices.Code, 
            line => line.Contains($"Code kept the success deployment of {olderCommit}", StringComparison.Ordinal));
        await GitHubWebhooks.DeploymentStatusAsync(sofa,
            sofa.GitHub.Deployments.Deploy(Demo, olderCommit, "success", "https://3333.sofa-trial.pages.dev"));
        await olderKept;
        var beforeItsHeadDeployed = await _flows.WorkItemUntilAsync(ines, project, "PREV-1", _ => true);
        await GitHubWebhooks.DeploymentStatusAsync(sofa, sofa.GitHub.Deployments.Deploy(Demo, head, "in_progress"));
        await GitHubWebhooks.DeploymentStatusAsync(sofa,
            sofa.GitHub.Deployments.Deploy(Demo, head, "success", "https://4444.sofa-trial.pages.dev", logUrl: "https://dash.cloudflare.com/4444"));
        var shown = await _flows.WorkItemUntilAsync(ines, project, "PREV-1", w => w.Preview is not null);
        var listed = await ListedAsync(ines, "PREV");

        Assert.Null(beforeItsHeadDeployed.Preview);
        Assert.Equal(new TestFlows.Preview("Ready", head, "https://4444.sofa-trial.pages.dev", null, null), shown.Preview);
        Assert.Equal("https://4444.sofa-trial.pages.dev", listed.Single(w => w.GetProperty("key").GetString() == "PREV-1").GetProperty("previewAddress").GetString());
    }

    [Fact]
    public async Task A_failure_for_the_head_is_told_to_Flow_with_its_description_and_log()
    {
        var head = new string('5', 40);
        var (jai, project) = await RootAwaitingItsPreviewAsync(FakeGitHub.Jai, "PREVF", "sofa-prevf", 920);
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 921, "opened", "PREVF-1: Add a theme switch", "sofa/PREVF-1", headSha: head);
        await _flows.WorkItemUntilAsync(jai, project, "PREVF-1", w => w.PullRequest?.State == "Open");

        await GitHubWebhooks.DeploymentStatusAsync(sofa,
            sofa.GitHub.Deployments.Deploy(Demo, head, "failure", logUrl: "https://github.com/acme/demo/actions/runs/5", description: "npm run build failed"));
        var failed = await _flows.WorkItemUntilAsync(jai, project, "PREVF-1", w => w.Preview is not null);
        var listed = await ListedAsync(jai, "PREVF");

        Assert.Equal(new TestFlows.Preview("Failed", head, null, "npm run build failed", "https://github.com/acme/demo/actions/runs/5"), failed.Preview);
        Assert.Equal(JsonValueKind.Null, listed.Single(w => w.GetProperty("key").GetString() == "PREVF-1").GetProperty("previewAddress").ValueKind);
    }

    [Fact]
    public async Task A_Preview_deployed_before_Sofa_followed_its_head_is_read_from_GitHub_once()
    {
        var head = new string('6', 40);
        var (kit, project) = await RootAwaitingItsPreviewAsync(FakeGitHub.Kit, "PREVR", "sofa-prevr", 930);
        sofa.GitHub.Deployments.Deploy(Demo, head, "success", "https://6666.sofa-trial.pages.dev");

        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 931, "opened", "PREVR-1: Add a theme switch", "sofa/PREVR-1", headSha: head);
        var shown = await _flows.WorkItemUntilAsync(kit, project, "PREVR-1", w => w.Preview is not null);
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 931, "edited", "PREVR-1: Add a theme switch to the header", "sofa/PREVR-1", headSha: head);
        await _flows.WorkItemUntilAsync(kit, project, "PREVR-1", w => w.PullRequest is not null);

        Assert.Equal(("Ready", "https://6666.sofa-trial.pages.dev"), (shown.Preview!.State, shown.Preview.Address));
        Assert.Single(sofa.GitHub.Deployments.Read, read => read == (Demo, head));
    }

    private async Task<(WebClientSignIn User, JsonElement Project)> RootAwaitingItsPreviewAsync(
        GitHubAccountOnFake account, string key, string label, long issue)
    {
        var (user, _) = await _flows.UserWithARunnerAsync(account, $"{account.Name}'s key");
        var project = await _flows.ProjectAsync(key, label, new() { ["Triage"] = "STUB: outcome small" }, previewEnvironment: "preview");
        sofa.GitHub.Write(Demo, issue, "Add a theme switch", "A switch between light and dark.");
        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a theme switch", label, account);
        await _flows.WorkItemUntilAsync(user, project, $"{key}-1", w => w.State == "AwaitsPreview");
        return (user, project);
    }

    private Task<List<string>> CodeFollowsAsync(string head) =>
        ServiceLogs.LoggedAsync(sofa, SofaServices.Code, line => line.Contains($"GitHub has no deployment of {head}", StringComparison.Ordinal));

    private async Task<List<JsonElement>> ListedAsync(WebClientSignIn user, string key)
    {
        using var read = await user.GetWithTokenAsync($"{await _runs.WorkspaceApiAsync()}/projects/{key}/work-items", Cancellation);
        read.EnsureSuccessStatusCode();
        return (await read.Content.ReadFromJsonAsync<List<JsonElement>>(Cancellation))!;
    }
}
