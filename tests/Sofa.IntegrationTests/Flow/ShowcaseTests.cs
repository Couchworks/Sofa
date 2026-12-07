using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Sofa.Contracts;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class ShowcaseTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;
    private const string Shop = "acme/shop";
    private const string ForgetsAScreenshotFirst = "STUB: forget a screenshot";
    private const string ReviewTakesAWhile = "STUB: take 8s";

    private readonly TestFlows _flows = new(sofa);
    private readonly TestRuns _runs = new(sofa);
    private readonly TestUsage _usage = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Preview_deployed_before_the_root_enters_Showcase_starts_the_Showcaser_at_once_whose_checks_without_a_screenshot_are_refused_until_it_attaches_them_and_whose_screenshots_and_Previews_opened_count_against_its_Project()
    {
        const long issue = 960;
        const long pullRequest = 961;
        const string head = "5b0a000000000000000000000000000000000001";
        var (lia, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Lia, "Lia's key");
        var project = await _flows.ProjectAsync("SHOW", "sofa-show",
            new() { ["Triage"] = "STUB: outcome small", ["Review"] = ReviewTakesAWhile, ["Showcase"] = ForgetsAScreenshotFirst }, previewEnvironment: "preview");
        sofa.GitHub.Deployments.Deploy(Demo, head, "success", "https://7777.sofa-trial.pages.dev");

        await LabelledAsync(issue, "sofa-show", FakeGitHub.Lia);
        await _flows.WorkItemUntilAsync(lia, project, "SHOW-1", w => w is { Phase: "Review", State: "Running" });
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, pullRequest, "opened", "SHOW-1: Add a theme switch", "sofa/SHOW-1", headSha: head);
        var readyDuringItsReview = await _flows.WorkItemUntilAsync(lia, project, "SHOW-1", w => w.Preview is not null);
        var showcased = await ShowcasedAsync(lia, project, "SHOW-1", runs: 1);
        var showcaser = showcased.Runs.Single(r => r.Phase == "Showcase");
        var brief = await _flows.BriefOfAsync(lia, showcaser.RunId);
        var refused = (await _runs.WholeTranscriptAsync(lia, showcaser.RunId))
            .Single(e => e.Role == "System" && e.Text?.StartsWith("stub_finish_refused: ", StringComparison.Ordinal) == true).Text!;
        var report = await _flows.ReportOnAsync(issue, "Showcase");
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, pullRequest, "closed", "SHOW-1: Add a theme switch", "sofa/SHOW-1", merged: true, headSha: head);
        var done = await _flows.WorkItemUntilAsync(lia, project, "SHOW-1", w => w.State == "Done");
        var opened = await OpenThePreviewAsync(lia, "SHOW", "SHOW-1", guideRunId: null);
        var openedFromItsGuide = await OpenThePreviewAsync(lia, "SHOW", "SHOW-1", showcaser.RunId);
        var ofNoSuchWorkItem = await OpenThePreviewAsync(lia, "SHOW", "SHOW-404", guideRunId: null);
        var usage = await _usage.UntilAsync(lia, TestUsage.DayOf(DateTimeOffset.UtcNow), "Project",
            u => u.Rows.SingleOrDefault(row => row.Name == "SHOW") is { Figures.PreviewsOpened: 2 } shown && shown.Figures.Runs == done.Runs.Count);

        Assert.Equal("Review", readyDuringItsReview.Phase);
        Assert.Contains("The Preview of commit 5b0a000 is at https://7777.sofa-trial.pages.dev: ", brief);
        Assert.Equal("stub_finish_refused: Check 1, The stub's first criterion is met., has no screenshot: take one in the Preview, attach it and name its path in the check's `screenshot`.", refused);
        Assert.Equal("Finished: showcased", showcaser.EndedAs);
        Assert.Equal((showcaser.RunId, head, "https://7777.sofa-trial.pages.dev"), (showcased.Guide!.RunId, showcased.Guide.Commit, showcased.Guide.PreviewAddress));
        Assert.Equal(
            [
                ("The stub's first criterion is met.", "https://7777.sofa-trial.pages.dev", "check-1.png"),
                ("The stub's second criterion is met.", "https://7777.sofa-trial.pages.dev", "check-2.png"),
            ],
            showcased.Guide!.Checks.Select(c => (c.Criterion, c.Address, c.Screenshot)));
        Assert.Equal(["Open the Preview.", "Look at criterion 1."], showcased.Guide.Checks[0].Steps);
        Assert.StartsWith("### Showcase · SHOW-1\n\nIt played back a recorded Run.\n\nShown in the Preview of 5b0a000 at https://7777.sofa-trial.pages.dev.\n\n"
            + "1. **The stub's first criterion is met.**\n   Its screenshot, check-1.png, is seen in Sofa.\n"
            + "2. **The stub's second criterion is met.**\n   Its screenshot, check-2.png, is seen in Sofa.\n\n", report.Body);
        Assert.EndsWith("/work-items/SHOW-1/validation)", report.Body);
        Assert.Equal("Done", done.State);
        Assert.Equal((HttpStatusCode.OK, "https://7777.sofa-trial.pages.dev"), opened);
        Assert.Equal((HttpStatusCode.OK, "https://7777.sofa-trial.pages.dev"), openedFromItsGuide);
        Assert.Equal((HttpStatusCode.NotFound, (string?)null), ofNoSuchWorkItem);
        var show = usage.Rows.Single(row => row.Name == "SHOW").Figures;
        Assert.Equal((done.Runs.Count, 0, StubWorker.CostOfARun * done.Runs.Count, 2, 2),
            (show.Runs, show.RunsWithoutFigures, show.Cost, show.Screenshots, show.PreviewsOpened));
    }

    [Fact]
    public async Task A_failed_Preview_waits_for_the_delegating_User_whose_Retry_waits_again_until_it_deploys()
    {
        const long issue = 965;
        const string head = "5b0f000000000000000000000000000000000001";
        var (ned, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Ned, "Ned's key");
        var project = await _flows.ProjectAsync("SHOWF", "sofa-showf", new() { ["Triage"] = "STUB: outcome small" }, previewEnvironment: "preview");
        await LabelledAsync(issue, "sofa-showf", FakeGitHub.Ned);
        await _flows.WorkItemUntilAsync(ned, project, "SHOWF-1", w => w is { Phase: "Showcase", State: "AwaitsPreview" });
        await HeadFollowedAsync(Demo, 966, "opened", "SHOWF-1: Add a theme switch", "sofa/SHOWF-1", head);

        await GitHubWebhooks.DeploymentStatusAsync(sofa,
            sofa.GitHub.Deployments.Deploy(Demo, head, "failure", logUrl: "https://github.com/acme/demo/actions/runs/8", description: "npm run build failed"));
        var failed = await _flows.WorkItemUntilAsync(ned, project, "SHOWF-1", w => w.Waiting?.Kind == "PreviewNotReady");
        var inbox = await _flows.InboxUntilAsync(ned, items => items.FirstOrDefault(i => i.WorkItemKey == "SHOWF-1"));
        using var retried = await _flows.DecideAsync(ned, project, "SHOWF-1", "preview/retry", new { });
        var waitingAgain = await _flows.WorkItemUntilAsync(ned, project, "SHOWF-1", w => w.State == "AwaitsPreview");
        await GitHubWebhooks.DeploymentStatusAsync(sofa, sofa.GitHub.Deployments.Deploy(Demo, head, "success", "https://8888.sofa-trial.pages.dev"));
        var showcased = await ShowcasedAsync(ned, project, "SHOWF-1", runs: 1);

        Assert.Equal(("AwaitsUser", "Showcase"), (failed.State, failed.Phase));
        Assert.Equal("The Preview of 5b0f000 failed: npm run build failed. Retry once it deploys again, or go on without a Preview.", failed.Waiting!.Why);
        Assert.Equal("PreviewNotReady", inbox.Kind);
        Assert.True(retried.IsSuccessStatusCode, await retried.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Null(waitingAgain.Waiting);
        Assert.Equal("https://8888.sofa-trial.pages.dev", showcased.Guide!.PreviewAddress);
    }

    [Fact]
    public async Task A_Preview_that_never_comes_waits_for_a_User_who_goes_on_without_one_and_the_Showcaser_shows_the_code_alone()
    {
        const long issue = 970;
        const string head = "5b0e000000000000000000000000000000000001";
        var (ora, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Ora, "Ora's key");
        var project = await _flows.ProjectAsync("SHOWN", "sofa-shown", new() { ["Triage"] = "STUB: outcome small" }, previewEnvironment: "preview");
        await LabelledAsync(issue, "sofa-shown", FakeGitHub.Ora);
        await _flows.WorkItemUntilAsync(ora, project, "SHOWN-1", w => w is { Phase: "Showcase", State: "AwaitsPreview" });
        await HeadFollowedAsync(Demo, 971, "opened", "SHOWN-1: Add a theme switch", "sofa/SHOWN-1", head);

        var ranOut = await _flows.WorkItemUntilAsync(ora, project, "SHOWN-1", w => w.Waiting?.Kind == "PreviewNotReady");
        using var goingOn = await _flows.DecideAsync(ora, project, "SHOWN-1", "preview/going-on-without", new { });
        var showcased = await ShowcasedAsync(ora, project, "SHOWN-1", runs: 1);
        var brief = await _flows.BriefOfAsync(ora, showcased.Guide!.RunId);

        Assert.Equal($"No Preview of 5b0e000 came within {(int)SofaApp.PreviewWaitsAtMost.TotalSeconds} seconds. Retry to wait for it again, or go on without a Preview.",
            ranOut.Waiting!.Why);
        Assert.True(goingOn.IsSuccessStatusCode, await goingOn.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Contains("## No Preview to show", brief);
        Assert.Equal((head, (string?)null), (showcased.Guide.Commit, showcased.Guide.PreviewAddress));
        Assert.All(showcased.Guide.Checks, check => Assert.Null(check.Screenshot));
    }

    [Fact]
    public async Task A_head_moved_after_Showcase_sends_the_root_back_to_Showcase_for_the_new_heads_Preview()
    {
        const long issue = 975;
        const long pullRequest = 976;
        const string head = "5b0b000000000000000000000000000000000001";
        const string movedHead = "5b0b000000000000000000000000000000000002";
        var (pax, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Pax, "Pax's key");
        var project = await _flows.ProjectAsync("SHOWM", "sofa-showm", new() { ["Triage"] = "STUB: outcome small" }, previewEnvironment: "preview");
        await LabelledAsync(issue, "sofa-showm", FakeGitHub.Pax);
        await _flows.WorkItemUntilAsync(pax, project, "SHOWM-1", w => w is { Phase: "Showcase", State: "AwaitsPreview" });
        await HeadFollowedAsync(Demo, pullRequest, "opened", "SHOWM-1: Add a theme switch", "sofa/SHOWM-1", head);
        await GitHubWebhooks.DeploymentStatusAsync(sofa, sofa.GitHub.Deployments.Deploy(Demo, head, "success", "https://5555.sofa-trial.pages.dev"));
        var first = await ShowcasedAsync(pax, project, "SHOWM-1", runs: 1);

        await HeadFollowedAsync(Demo, pullRequest, "synchronize", "SHOWM-1: Add a theme switch", "sofa/SHOWM-1", movedHead);
        var waitingForTheNewHeads = await _flows.WorkItemUntilAsync(pax, project, "SHOWM-1", w => w.State == "AwaitsPreview");
        await GitHubWebhooks.DeploymentStatusAsync(sofa, sofa.GitHub.Deployments.Deploy(Demo, movedHead, "success", "https://6666.sofa-trial.pages.dev"));
        var again = await ShowcasedAsync(pax, project, "SHOWM-1", runs: 2);
        var report = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.CommentsOn(Demo, issue)
            .SingleOrDefault(c => c.Body.StartsWith("### Showcase · SHOWM-1", StringComparison.Ordinal) && c.Body.Contains("https://6666.sofa-trial.pages.dev", StringComparison.Ordinal))));

        Assert.Equal(head, first.Guide!.Commit);
        Assert.Equal("Showcase", waitingForTheNewHeads.Phase);
        Assert.NotEqual(first.Guide.RunId, again.Guide!.RunId);
        Assert.Equal((movedHead, "https://6666.sofa-trial.pages.dev"), (again.Guide.Commit, again.Guide.PreviewAddress));
        Assert.Equal([(first.Guide.RunId, head)], again.EarlierGuides!.Select(g => (g.RunId, g.Commit)));
        Assert.Equal(1, report.Edits);
    }

    [Fact]
    public async Task A_split_roots_Showcase_comes_once_its_last_child_merged_into_its_Integration_branch()
    {
        const long issue = 380;
        const string head = "5b05000000000000000000000000000000000001";
        var flows = new TestFlows(sofa, Shop);
        var branches = new TestIntegrationBranches(sofa, Shop);
        var (rex, _) = await flows.UserWithARunnerAsync(FakeGitHub.Rex, "Rex's key", runsAtOnce: 3);
        var project = await flows.ProjectAsync("SHOWS", "sofa-shows", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = TestIntegrationBranches.TwoChildren,
        }, specGate: "Auto", previewEnvironment: "preview");
        await branches.SplitAsync(rex, project, issue, "SHOWS", "sofa-shows", FakeGitHub.Rex);
        foreach (var (key, title, number) in new[] { ("SHOWS-2", "Settings page", 450L), ("SHOWS-3", "Theme switch", 451L) })
        {
            await flows.WorkItemUntilAsync(rex, project, key, w => w.State == "AwaitsPullRequest");
            await branches.MergedIntoTheIntegrationBranchAsync(rex, project, number, key, title, "SHOWS-1");
            await flows.WorkItemUntilAsync(rex, project, key, w => w.State == "Done");
        }

        var rootPullRequest = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.PullRequestsOpenedBySofa.SingleOrDefault(p => p.HeadBranch == "sofa/SHOWS-1")));
        var waiting = await flows.WorkItemUntilAsync(rex, project, "SHOWS-1", w => w is { Phase: "Showcase", State: "AwaitsPreview", PullRequest: not null });
        await HeadFollowedAsync(Shop, rootPullRequest.Number, "synchronize", rootPullRequest.Title, "sofa/SHOWS-1", head);
        await GitHubWebhooks.DeploymentStatusAsync(sofa, sofa.GitHub.Deployments.Deploy(Shop, head, "success", "https://4444.sofa-shows.pages.dev"));
        var showcased = await ShowcasedAsync(rex, project, "SHOWS-1", runs: 1, flows);
        var integratedReport = await flows.ReportOnAsync(issue, "Integrated");

        Assert.Null(waiting.Waiting);
        Assert.Equal((head, "https://4444.sofa-shows.pages.dev"), (showcased.Guide!.Commit, showcased.Guide.PreviewAddress));
        Assert.Contains(rootPullRequest.Url, integratedReport.Body);
    }

    [Fact]
    public async Task A_Project_naming_no_Preview_environment_skips_Showcase_and_its_root_awaits_its_pull_request_after_its_Review()
    {
        const long issue = 985;
        var (sol, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Sol, "Sol's key");
        var project = await _flows.ProjectAsync("NOSHOW", "sofa-noshow", new() { ["Triage"] = "STUB: outcome small" });

        await LabelledAsync(issue, "sofa-noshow", FakeGitHub.Sol);
        var reviewed = await _flows.WorkItemUntilAsync(sol, project, "NOSHOW-1", w => w.State == "AwaitsPullRequest");

        Assert.Equal("Review", reviewed.Phase);
        Assert.DoesNotContain(reviewed.Runs, r => r.Phase == "Showcase");
    }

    private async Task LabelledAsync(long issue, string label, GitHubAccountOnFake by)
    {
        sofa.GitHub.Write(Demo, issue, "Add a theme switch", "A switch between light and dark.");
        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a theme switch", label, by);
    }

    private async Task HeadFollowedAsync(string repository, long number, string action, string title, string branch, string head)
    {
        var followed = ServiceLogs.LoggedAsync(sofa, SofaServices.Code, line => line.Contains($"GitHub has no deployment of {head}", StringComparison.Ordinal));
        await GitHubWebhooks.PullRequestAsync(sofa, repository, number, action, title, branch, headSha: head);
        await followed;
    }

    private async Task<(HttpStatusCode Status, string? Address)> OpenThePreviewAsync(WebClientSignIn user, string key, string workItemKey, Guid? guideRunId)
    {
        using var opened = await user.PostAsJsonAsync(
            $"{await _runs.WorkspaceApiAsync()}/projects/{key}/work-items/{workItemKey}/preview/openings", new { guideRunId }, Cancellation);
        return (opened.StatusCode, opened.IsSuccessStatusCode ? (await opened.Content.ReadFromJsonAsync<OpenedPreview>(Cancellation))!.Address : null);
    }

    private Task<WorkItem> ShowcasedAsync(WebClientSignIn user, JsonElement project, string key, int runs, TestFlows? flows = null) =>
        (flows ?? _flows).WorkItemUntilAsync(user, project, key,
            w => w is { Phase: "Validate", State: "AwaitsValidation" } && w.Runs.Count(r => r.Phase == "Showcase" && r.EndedAs == "Finished: showcased") == runs);

    private sealed record OpenedPreview(string Address);
}
