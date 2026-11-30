using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;
using Sofa.Contracts;

namespace Sofa.IntegrationTests;

public partial class FlowTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;
    private const string TheQuestion = "Should the toggle follow the system setting by default?";
    private const string TheAnswer = "Yes, follow the system setting.";
    private static readonly TimeSpan SettlesWithin = TimeSpan.FromSeconds(120);
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];

    private readonly TestRuns _runs = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_labelled_issue_goes_through_Triage_Spec_with_a_Question_Plan_and_Implement_and_merging_its_pull_request_finishes_it()
    {
        const long issue = 90;
        var (rae, raeId) = await UserWithARunnerAsync(FakeGitHub.Rae, "Rae's key");
        var project = await ProjectAsync("FLOW", "sofa-flow", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Spec"] = $"STUB: ask once {TheQuestion}",
            ["Implement"] = "STUB: attach a screenshot",
        });
        sofa.GitHub.Write(Demo, issue, "Add a dark mode toggle", "A toggle in the header.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a dark mode toggle", "sofa-flow", FakeGitHub.Rae);
        var asking = await WorkItemUntilAsync(rae, project, "FLOW-1", w => w.State == "AwaitsAnswer");
        var question = Assert.Single(asking.Questions);
        var questionInTheInbox = await InboxUntilAsync(rae, items => items.SingleOrDefault(i => i.Kind == "Question" && i.Title.StartsWith("FLOW-1", StringComparison.Ordinal)));
        var questionOnTheIssue = await EventuallyAsync(() =>
            Task.FromResult(sofa.GitHub.CommentsOn(Demo, issue).SingleOrDefault(c => c.Body.StartsWith("### Question from Spec · FLOW-1", StringComparison.Ordinal))));

        await GitHubWebhooks.CommentedAsync(sofa, Demo, issue, sofa.GitHub.NextCommentId(), TheAnswer, FakeGitHub.Rae);
        var specified = await WorkItemUntilAsync(rae, project, "FLOW-1", w => w is { State: "AwaitsApproval", Phase: "Spec" });
        var specReport = await ReportOnAsync(issue, "Spec");
        var inboxWhileTheSpecWaits = await InboxUntilAsync(rae, items =>
            items.Any(i => i.Kind == "Approval") && !items.Any(i => i.Kind == "Question" && i.Title.StartsWith("FLOW-1", StringComparison.Ordinal)) ? items : null);
        var specRun = specified.Runs.Last(r => r.Phase == "Spec");
        var specTranscript = await _runs.WholeTranscriptAsync(rae, specRun.RunId);

        var approvingTheSpec = await DecideAsync(rae, project, "FLOW-1", "phases/Spec/approval", new { });
        var planned = await WorkItemUntilAsync(rae, project, "FLOW-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var sendingThePlanBack = await DecideAsync(rae, project, "FLOW-1", "phases/Plan/sending-back", new { comment = "Keep the toggle in the header." });
        var replanned = await WorkItemUntilAsync(rae, project, "FLOW-1",
            w => w is { State: "AwaitsApproval", Phase: "Plan" } && w.Runs.Count(r => r.Phase == "Plan") == 8);
        var replanTranscript = await _runs.WholeTranscriptAsync(rae, replanned.Runs.Last(r => r.Phase == "Plan").RunId);
        var planReport = await EventuallyAsync(async () => await ReportOnAsync(issue, "Plan") is { Edits: 1 } edited ? edited : null);

        await DecideAsync(rae, project, "FLOW-1", "phases/Plan/approval", new { });
        var implemented = await WorkItemUntilAsync(rae, project, "FLOW-1", w => w.State == "AwaitsPullRequest");
        var implementRun = implemented.Runs.Single(r => r.Phase == "Implement");
        var implementDetails = await _runs.UntilAsync(rae, implementRun.RunId, r => r.State == "Finished");
        var brief = await BriefOfAsync(rae, implementRun.RunId);
        var screenshot = await ScreenshotOfAsync(rae, implementRun.RunId);
        var implementReport = await ReportOnAsync(issue, "Implement");

        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 91, "opened", "FLOW-1: Add a dark mode toggle", "sofa/FLOW-1");
        await WorkItemUntilAsync(rae, project, "FLOW-1", w => w.PullRequest?.State == "Open");
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 91, "closed", "FLOW-1: Add a dark mode toggle", "sofa/FLOW-1", merged: true);
        var done = await WorkItemUntilAsync(rae, project, "FLOW-1", w => w.State == "Done");
        var lastReport = await ReportOnAsync(issue, "Merged");
        await EventuallyAsync(() => Task.FromResult(sofa.GitHub.ChangesOf(Demo, issue).Contains("closed as completed") ? true : (bool?)null));
        var inboxOnceDone = await InboxUntilAsync(rae, items => items.Any(i => i.Title.StartsWith("FLOW-1", StringComparison.Ordinal)) ? null : items);

        Assert.Equal(("Spec", "Full", TheQuestion), (asking.Phase, asking.Track, question.Text));
        Assert.Contains(TheQuestion, questionInTheInbox.Detail);
        Assert.Contains(TheQuestion, questionOnTheIssue.Body);
        Assert.Contains(specTranscript, e => (e.ToolResult ?? "").Contains(TheAnswer, StringComparison.Ordinal));
        Assert.Equal(["Triage", "Spec", "Spec"], specified.Runs.Select(r => r.Phase));
        Assert.Equal("Finished: specified", specRun.EndedAs);
        Assert.Contains("It played back a recorded Run.", specReport.Body);
        Assert.DoesNotContain(sofa.GitHub.CommentsOn(Demo, issue), c => c.Body.StartsWith("### Triage", StringComparison.Ordinal));
        Assert.DoesNotContain(inboxWhileTheSpecWaits, i => i.Kind == "Question" && i.Title.StartsWith("FLOW-1", StringComparison.Ordinal));
        Assert.Equal(HttpStatusCode.OK, approvingTheSpec.StatusCode);

        Assert.Equal("Approved", planned.PhaseEnds.Single(e => e.Phase == "Spec").Standing);
        Assert.Equal(HttpStatusCode.OK, sendingThePlanBack.StatusCode);
        Assert.Equal(("SentBack", "Keep the toggle in the header."),
            (replanned.PhaseEnds.First(e => e.Phase == "Plan").Standing, replanned.PhaseEnds.First(e => e.Phase == "Plan").Comment));
        Assert.Contains(replanTranscript, e => (e.ToolResult ?? "").Contains("> Keep the toggle in the header.", StringComparison.Ordinal));
        Assert.Equal(1, planReport.Edits);

        Assert.Equal("implemented", implementDetails.Outcome);
        Assert.Contains("on a Run of its Implement Phase on Work Item FLOW-1: Add a dark mode toggle.", brief);
        Assert.Contains("Its key, FLOW-1, starts the title of any pull request you open.", brief);
        Assert.Contains("STUB: attach a screenshot", brief);
        Assert.Equal(PngSignature, screenshot.Take(PngSignature.Length));
        Assert.Contains("Attached in Sofa: screenshot.png", implementReport.Body);

        Assert.Equal(("Done", "Merged", 91L), (done.State, done.PullRequest!.State, done.PullRequest.Number));
        Assert.StartsWith("https://github.com/acme/demo/pull/91 is merged, so FLOW-1 is done.", lastReport.Body["### Merged · FLOW-1\n\n".Length..]);
        Assert.Equal(0, (await ReportOnAsync(issue, "Implement")).Edits);
        Assert.Equal(["+sofa: triage", "-sofa: triage", "+sofa: spec", "-sofa: spec", "+sofa: plan", "-sofa: plan", "+sofa: implement", "-sofa: implement", "+sofa: review", "-sofa: review", "closed as completed"],
            sofa.GitHub.ChangesOf(Demo, issue));
        Assert.DoesNotContain(inboxOnceDone, i => i.Title.StartsWith("FLOW-1", StringComparison.Ordinal));
    }

    [Fact]
    public async Task On_the_Small_Track_Spec_is_skipped_the_plan_is_left_Unverified_and_a_pull_request_closed_unmerged_waits_in_the_Inbox()
    {
        const long issue = 95;
        var (sam, _) = await UserWithARunnerAsync(FakeGitHub.Sam, "Sam's key");
        var project = await ProjectAsync("SMALL", "sofa-small", new() { ["Triage"] = "STUB: outcome small" });
        sofa.GitHub.Write(Demo, issue, "Fix the typo in the header", "It says Sofaa.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Fix the typo in the header", "sofa-small", FakeGitHub.Sam);
        var implemented = await WorkItemUntilAsync(sam, project, "SMALL-1", w => w.State == "AwaitsPullRequest");
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 96, "opened", "SMALL-1: Fix the typo", "sofa/SMALL-1");
        await WorkItemUntilAsync(sam, project, "SMALL-1", w => w.PullRequest?.State == "Open");
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 96, "closed", "SMALL-1: Fix the typo", "sofa/SMALL-1");
        var closed = await WorkItemUntilAsync(sam, project, "SMALL-1", w => w.State == "AwaitsUser");
        var waiting = await InboxUntilAsync(sam, items => items.SingleOrDefault(i => i.Kind == "PullRequestClosedUnmerged"));
        var lookedAt = await DecideAsync(sam, project, "SMALL-1", "phases/Plan/approval", new { });
        var verified = await WorkItemUntilAsync(sam, project, "SMALL-1", w => w.PhaseEnds.Any(e => e is { Phase: "Plan", Standing: "Verified" }));

        Assert.Equal("Small", implemented.Track);
        Assert.Equal(["Triage", "Plan", "Implement", "Review", "Review"], implemented.Runs.Select(r => r.Phase));
        Assert.Equal(("ReviewAfterwards", "Unverified"),
            (implemented.PhaseEnds.Single(e => e.Phase == "Plan").Gate, implemented.PhaseEnds.Single(e => e.Phase == "Plan").Standing));
        Assert.Contains(sofa.GitHub.CommentsOn(Demo, issue), c => c.Body.StartsWith("### Plan · SMALL-1", StringComparison.Ordinal));
        Assert.DoesNotContain(sofa.GitHub.CommentsOn(Demo, issue), c => c.Body.StartsWith("### Spec", StringComparison.Ordinal));
        Assert.Equal(("PullRequestClosedUnmerged", "ClosedUnmerged"), (closed.Waiting!.Kind, closed.PullRequest!.State));
        Assert.Equal(("https://github.com/acme/demo/pull/96", "SMALL-1: Fix the typo in the header"), (waiting.Url, waiting.Title));
        Assert.Equal(HttpStatusCode.OK, lookedAt.StatusCode);
        Assert.Equal("AwaitsUser", verified.State);
    }

    [Fact]
    public async Task Only_a_pull_request_merged_into_the_default_branch_finishes_a_Work_Item()
    {
        const long issue = 140;
        var (vic, _) = await UserWithARunnerAsync(FakeGitHub.Vic, "Vic's key");
        var project = await ProjectAsync("BASE", "sofa-base", new() { ["Triage"] = "STUB: outcome small" });
        sofa.GitHub.Write(Demo, issue, "Fix the footer's link", "It points at the old site.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Fix the footer's link", "sofa-base", FakeGitHub.Vic);
        await WorkItemUntilAsync(vic, project, "BASE-1", w => w.State == "AwaitsPullRequest");
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 141, "opened", "BASE-1: Fix the link", "sofa/BASE-1", baseBranch: "release");
        await WorkItemUntilAsync(vic, project, "BASE-1", w => w.PullRequest is { Number: 141, State: "Open" });
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 141, "closed", "BASE-1: Fix the link", "sofa/BASE-1", merged: true, baseBranch: "release");
        var mergedElsewhere = await WorkItemUntilAsync(vic, project, "BASE-1", w => w.PullRequest?.State == "Merged");
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 142, "opened", "BASE-1: Fix the link on main", "sofa/BASE-1");
        await WorkItemUntilAsync(vic, project, "BASE-1", w => w.PullRequest is { Number: 142, State: "Open" });
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 142, "closed", "BASE-1: Fix the link on main", "sofa/BASE-1", merged: true);
        var done = await WorkItemUntilAsync(vic, project, "BASE-1", w => w.State == "Done");

        Assert.Equal(("AwaitsPullRequest", 141L), (mergedElsewhere.State, mergedElsewhere.PullRequest!.Number));
        Assert.Equal(142L, done.PullRequest!.Number);
    }

    [Fact]
    public async Task A_pull_request_left_conflicting_by_a_merge_into_main_waits_in_the_Inbox_and_Resolve_sends_it_back_to_the_Builder()
    {
        const long issue = 150;
        const long pull = 151;
        var (xan, _) = await UserWithARunnerAsync(FakeGitHub.Xan, "Xan's key");
        var project = await ProjectAsync("CONF", "sofa-conf", new() { ["Triage"] = "STUB: outcome small" });
        sofa.GitHub.Write(Demo, issue, "Fix the header's title", "It says Sofaa.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Fix the header's title", "sofa-conf", FakeGitHub.Xan);
        await WorkItemUntilAsync(xan, project, "CONF-1", w => w.State == "AwaitsPullRequest");
        sofa.GitHub.PullRequests[(Demo, pull)] = new("CONF-1: Fix the title", "sofa/CONF-1", Merged: false, Closed: false);
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, pull, "opened", "CONF-1: Fix the title", "sofa/CONF-1");
        await WorkItemUntilAsync(xan, project, "CONF-1", w => w.PullRequest?.State == "Open");
        sofa.GitHub.PullRequests[(Demo, pull)] = new("CONF-1: Fix the title", "sofa/CONF-1", Merged: false, Closed: false, Mergeable: false, NotWorkedOutFor: 1);
        await GitHubWebhooks.PushedAsync(sofa, Demo, "refs/heads/main", new string('a', 40), new string('b', 40), FakeGitHub.Rae.Login);
        var conflicting = await WorkItemUntilAsync(xan, project, "CONF-1", w => w.Waiting?.Kind == "PullRequestConflicting");
        var inTheInbox = await InboxUntilAsync(xan, items => items.SingleOrDefault(i => i.Kind == "PullRequestConflicting"));

        var resolving = await DecideAsync(xan, project, "CONF-1", "pull-request/resolution", new { });
        var resolved = await WorkItemUntilAsync(xan, project, "CONF-1",
            w => w.State == "AwaitsPullRequest" && w.Runs.Count(r => r.Phase == "Implement") == 2);
        var brief = await BriefOfAsync(xan, resolved.Runs.Last(r => r.Phase == "Implement").RunId);
        sofa.GitHub.PullRequests[(Demo, pull)] = new("CONF-1: Fix the title", "sofa/CONF-1", Merged: false, Closed: false);
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, pull, "synchronize", "CONF-1: Fix the title", "sofa/CONF-1");
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, pull, "closed", "CONF-1: Fix the title", "sofa/CONF-1", merged: true);
        var done = await WorkItemUntilAsync(xan, project, "CONF-1", w => w.State == "Done");
        var inboxOnceDone = await InboxUntilAsync(xan, items => items.Any(i => i.Title.StartsWith("CONF-1", StringComparison.Ordinal)) ? null : items);

        Assert.Equal(("AwaitsUser", "Review"), (conflicting.State, conflicting.Phase));
        Assert.Contains("https://github.com/acme/demo/pull/151 conflicts with the main branch", conflicting.Waiting!.Why);
        Assert.Equal("https://github.com/acme/demo/pull/151", inTheInbox.Url);
        Assert.Equal(HttpStatusCode.OK, resolving.StatusCode);
        Assert.Contains("## Resolving a conflict", brief);
        Assert.Contains("https://github.com/acme/demo/pull/151 conflicts with the main branch", brief);
        Assert.Equal(151L, done.PullRequest!.Number);
        Assert.DoesNotContain(inboxOnceDone, i => i.Title.StartsWith("CONF-1", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_User_changes_the_Track_and_answers_in_Sofa_which_settles_the_Question_on_the_issue_and_shows_live()
    {
        const long issue = 120;
        var (lee, _) = await UserWithARunnerAsync(FakeGitHub.Lee, "Lee's key");
        var project = await ProjectAsync("LIVE", "sofa-live", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Spec"] = $"STUB: ask once {TheQuestion}",
        });
        await using var live = await LiveUpdates.ConnectAsync(sofa, lee, (await sofa.SetUp).FirstUser.WorkspaceId, Cancellation);
        sofa.GitHub.Write(Demo, issue, "Add a dark mode toggle", "A toggle in the header.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a dark mode toggle", "sofa-live", FakeGitHub.Lee);
        var asking = await WorkItemUntilAsync(lee, project, "LIVE-1", w => w.State == "AwaitsAnswer");
        var question = Assert.Single(asking.Questions);
        var inTheInbox = await InboxUntilAsync(lee, items => items.SingleOrDefault(i => i.Kind == "Question" && i.WorkItemKey == "LIVE-1"));
        await EventuallyAsync(() => Task.FromResult(sofa.GitHub.CommentsOn(Demo, issue).SingleOrDefault(c => c.Body.StartsWith("### Question from Spec · LIVE-1", StringComparison.Ordinal))));
        using var changingTheTrack = await lee.SendAsync(HttpMethod.Put,
            $"{await _runs.WorkspaceApiAsync()}/projects/LIVE/work-items/LIVE-1/track", new { track = "Small" }, Cancellation);
        var onTheSmallTrack = await changingTheTrack.Content.ReadFromJsonAsync<WorkItem>(Cancellation);

        using var answering = await DecideAsync(lee, project, "LIVE-1", $"questions/{question.Id}/answer", new { answer = TheAnswer });
        var specified = await WorkItemUntilAsync(lee, project, "LIVE-1", w => w is { State: "AwaitsApproval", Phase: "Spec" });
        var settledOnTheIssue = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.CommentsOn(Demo, issue)
            .SingleOrDefault(c => c.Body.StartsWith("### Question from Spec · LIVE-1", StringComparison.Ordinal) && c.Body.Contains("Answered in Sofa", StringComparison.Ordinal))));
        await GitHubWebhooks.CommentedAsync(sofa, Demo, issue, sofa.GitHub.NextCommentId(), "No, keep it light.", FakeGitHub.Lee);
        await DecideAsync(lee, project, "LIVE-1", "phases/Spec/approval", new { });
        var implementing = await WorkItemUntilAsync(lee, project, "LIVE-1", w => w.State == "AwaitsPullRequest");
        var specTranscript = await _runs.WholeTranscriptAsync(lee, specified.Runs.Last(r => r.Phase == "Spec").RunId);
        await EventuallyAsync(() => Task.FromResult(live.HeardThatWorkItemChanged("LIVE-1") && live.HeardThatTheInboxChanged
            && live.HeardThatRunChanged(implementing.Runs.Last().RunId) ? (bool?)true : null));

        Assert.Equal(HttpStatusCode.OK, changingTheTrack.StatusCode);
        Assert.Equal(("Small", true), (onTheSmallTrack!.Track, onTheSmallTrack.TrackChosenByAUser));
        Assert.Equal("LIVE-1: Add a dark mode toggle", inTheInbox.Title);
        Assert.Equal(HttpStatusCode.OK, answering.StatusCode);
        Assert.Contains($"> {TheAnswer}", settledOnTheIssue.Body);
        Assert.Equal(TheAnswer, Assert.Single(implementing.Questions).Answer);
        Assert.Equal(2, implementing.Runs.Count(r => r.Phase == "Spec"));
        Assert.Equal(("ReviewAfterwards", "Unverified"),
            (implementing.PhaseEnds.Single(e => e.Phase == "Plan").Gate, implementing.PhaseEnds.Single(e => e.Phase == "Plan").Standing));
        var start = specTranscript.First();
        Assert.Contains("mcp__sofa__finish", start.Text);
        Assert.DoesNotContain("WebFetch", start.Text);
        Assert.DoesNotContain(specTranscript, e => e.Text?.Contains("thinking_tokens", StringComparison.Ordinal) == true);
    }

    [Fact]
    public async Task A_Users_Retry_of_a_Run_gone_wrong_shows_on_the_Work_Item_at_once()
    {
        const long issue = 130;
        var (noa, _) = await UserWithARunnerAsync(FakeGitHub.Noa, "Noa's key");
        var project = await ProjectAsync("RETRY", "sofa-retry", new() { ["Triage"] = "STUB: hang" });
        sofa.GitHub.Write(Demo, issue, "Something that hangs", "It hangs.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Something that hangs", "sofa-retry", FakeGitHub.Noa);
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var running = await WorkItemUntilAsync(noa, project, "RETRY-1", w => w.State == "Running" && w.Runs.Count == attempt);
            var runId = running.Runs.Last().RunId;
            await _runs.RunningContainerAsync(noa, runId);
            await StubWorker.KillAsync(runId, Cancellation);
        }

        var goneWrong = await WorkItemUntilAsync(noa, project, "RETRY-1", w => w is { State: "AwaitsUser", Waiting.Kind: "RunGoneWrong" });
        using var retrying = await noa.PostAsJsonAsync($"{await _runs.WorkspaceApiAsync()}/runs/{goneWrong.Waiting!.WaitId}/retry", null, Cancellation);
        var retry = (await retrying.Content.ReadFromJsonAsync<TestRuns.Run>(Cancellation))!;
        var following = await WorkItemUntilAsync(noa, project, "RETRY-1", w => w.State == "Running" && w.Runs.Any(r => r.RunId == retry.Id));
        var retryWhileFollowed = await _runs.UntilAsync(noa, retry.Id, _ => true);
        using var stopping = await noa.PostAsJsonAsync($"{await _runs.WorkspaceApiAsync()}/runs/{retry.Id}/stop", null, Cancellation);

        Assert.Equal(HttpStatusCode.OK, retrying.StatusCode);
        Assert.Null(following.Waiting);
        Assert.Equal(goneWrong.Waiting.WaitId, following.Runs.Single(r => r.RunId == retry.Id).RetryOf);
        Assert.Contains(retryWhileFollowed.State, new[] { "Waiting", "Running" });
    }

    [Fact]
    public async Task A_Run_past_its_tokens_refresh_time_gets_a_fresh_Repository_token_in_its_container()
    {
        var (sam, samId) = await UserWithARunnerAsync(FakeGitHub.Sam, "Sam's key");

        var runId = await _runs.StartAsync(samId, "Implement", "STUB: take 20s STUB: tell its secrets");
        var refreshed = await _runs.LoggedByAsync(SofaServices.Execution, line => line.Contains($"Refreshed Run {runId}'s Repository token", StringComparison.Ordinal));
        await _runs.UntilAsync(sam, runId, r => r.State == "Finished");
        var transcript = await _runs.WholeTranscriptAsync(sam, runId);

        Assert.Contains("until", refreshed);
        Assert.Contains(transcript, e => e.Text == "GH_TOKEN=[scrubbed] ANTHROPIC_API_KEY=[scrubbed]");
    }

    [Fact]
    public async Task A_Full_Requests_Plan_runs_its_three_Planners_at_once_on_a_Runner_running_three_before_the_Leads_Synthesis()
    {
        var (yan, _) = await UserWithARunnerAsync(FakeGitHub.Yan, "Yan's key", runsAtOnce: 3);

        var (panel, synthesis, _) = await PlannedByAPanelAsync(yan, "PANEL", "sofa-panel", 160);

        Assert.True(panel.Max(r => r.StartedAt!.Value) < panel.Min(r => r.EndedAt!.Value),
            $"The Planners' Runs didn't all run at once: {string.Join("; ", panel.Select(r => $"{r.StartedAt:O} to {r.EndedAt:O}"))}");
        Assert.True(synthesis.StartedAt >= panel.Max(r => r.EndedAt!.Value));
    }

    [Fact]
    public async Task A_Full_Requests_Plan_runs_its_three_Planners_one_after_another_on_a_Runner_running_one_before_the_Leads_Synthesis()
    {
        var (zoe, _) = await UserWithARunnerAsync(FakeGitHub.Zoe, "Zoe's key", runsAtOnce: 1);

        var (panel, synthesis, lastPlannerRead) = await PlannedByAPanelAsync(zoe, "ONEBYONE", "sofa-one-by-one", 170);

        var inTurn = panel.OrderBy(r => r.StartedAt).ToList();
        Assert.True(inTurn[1].StartedAt >= inTurn[0].EndedAt && inTurn[2].StartedAt >= inTurn[1].EndedAt,
            $"The Planners' Runs overlapped: {string.Join("; ", inTurn.Select(r => $"{r.StartedAt:O} to {r.EndedAt:O}"))}");
        Assert.True(synthesis.StartedAt >= inTurn[2].EndedAt);
        Assert.DoesNotContain("on its Panel by the", lastPlannerRead);
    }

    [Fact]
    public async Task A_Planners_Run_gone_wrong_waits_in_the_Inbox_and_going_on_without_it_synthesises_the_plans_that_finished()
    {
        const long issue = 180;
        var (ola, _) = await UserWithARunnerAsync(FakeGitHub.Ola, "Ola's key", runsAtOnce: 3);
        var project = await ProjectAsync("WITHOUT", "sofa-without", new() { ["Triage"] = "STUB: outcome full" }, specGate: "Auto");
        await ChangeAgentAsync(project, "Robust Planner", "STUB: hang");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-without", FakeGitHub.Ola);
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var running = await WorkItemUntilAsync(ola, project, "WITHOUT-1",
                w => w.Runs.Count(r => r.AgentName == "Robust Planner") == attempt && w.Runs.Last(r => r.AgentName == "Robust Planner").EndedAs is null);
            var runId = running.Runs.Last(r => r.AgentName == "Robust Planner").RunId;
            await _runs.RunningContainerAsync(ola, runId);
            await StubWorker.KillAsync(runId, Cancellation);
        }

        var goneWrong = await WorkItemUntilAsync(ola, project, "WITHOUT-1", w => w is { State: "AwaitsUser", Waiting.Kind: "RunGoneWrong" });
        var inTheInbox = await InboxUntilAsync(ola, items => items.SingleOrDefault(i => i.Kind == "RunGoneWrong" && i.WorkItemKey == "WITHOUT-1"));
        using var goingOnWithout = await DecideAsync(ola, project, "WITHOUT-1", $"runs/{goneWrong.Waiting!.WaitId}/going-on-without", new { });
        var planned = await WorkItemUntilAsync(ola, project, "WITHOUT-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var brief = await BriefOfAsync(ola, planned.Runs.Single(r => r.Step == "Synthesis").RunId);

        Assert.True(goneWrong.Waiting.MayGoOnWithoutIt);
        Assert.Equal("Robust Planner", goneWrong.Runs.Single(r => r.RunId == goneWrong.Waiting.WaitId).AgentName);
        Assert.Equal(goneWrong.Waiting.Why, inTheInbox.Detail);
        Assert.Equal(HttpStatusCode.OK, goingOnWithout.StatusCode);
        Assert.True(planned.Runs.Single(r => r.RunId == goneWrong.Waiting.WaitId).GoneOnWithout);
        Assert.Contains("- the Robust Planner's Run went wrong, and a User went on without it", brief);
        Assert.Contains("- the Simplest Planner's plan, the Contribution of Run", brief);
        Assert.Contains("- the Experience Planner's plan, the Contribution of Run", brief);
    }

    [Fact]
    public async Task A_Discussion_in_which_every_Planner_agrees_skips_the_revision_and_takes_the_Synthesis_to_the_Approve_Gate()
    {
        const long issue = 190;
        var (abe, _) = await UserWithARunnerAsync(FakeGitHub.Abe, "Abe's key", runsAtOnce: 3);
        var project = await ProjectAsync("AGREE", "sofa-agree", new() { ["Triage"] = "STUB: outcome full" }, specGate: "Auto");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-agree", FakeGitHub.Abe);
        var planned = await WorkItemUntilAsync(abe, project, "AGREE-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var synthesis = planned.Runs.Single(r => r.Step == "Synthesis");
        var comments = planned.Runs.Where(r => r.Step == "Comment").ToList();
        var commentBrief = await BriefOfAsync(abe, comments[1].RunId);
        var commentRead = WorkItemReadIn(await _runs.WholeTranscriptAsync(abe, comments[1].RunId));

        Assert.Equal(["Simplest Planner", "Robust Planner", "Experience Planner"], comments.Select(r => r.AgentName));
        Assert.All(comments, comment => Assert.Equal((1, "Finished: agrees"), (comment.Round, comment.EndedAs)));
        Assert.DoesNotContain(planned.Runs, r => r.Step == "Revision");
        Assert.Contains("## Commenting on the plan, round 1 of 2", commentBrief);
        Assert.Contains($"the Lead's plan, the Contribution of Run {synthesis.RunId}", commentBrief);
        Assert.Contains($"the Synthesis by the Lead (Run {synthesis.RunId})", commentRead);
        var end = Assert.Single(planned.PhaseEnds, e => e.Phase == "Plan");
        Assert.Equal((synthesis.RunId, false), (end.RunId, end.RanOutOfRounds));
        Assert.Equal("Its Plan waits for a User's approval.", planned.Waiting!.Why);
    }

    [Fact]
    public async Task A_Discussion_ends_by_agreement_when_the_Lead_answers_a_Planners_objection_and_its_revision_waits_at_the_Gate()
    {
        const long issue = 200;
        var (bo, _) = await UserWithARunnerAsync(FakeGitHub.Bo, "Bo's key", runsAtOnce: 3);
        var project = await ProjectAsync("AGREED", "sofa-agreed", new() { ["Triage"] = "STUB: outcome full" }, specGate: "Auto");
        await ChangeAgentAsync(project, "Robust Planner", "STUB: outcome objects");
        await ChangeAgentAsync(project, "Lead", "STUB: outcome agreed");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-agreed", FakeGitHub.Bo);
        var planned = await WorkItemUntilAsync(bo, project, "AGREED-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var revision = Assert.Single(planned.Runs, r => r.Step == "Revision");
        var robustComment = planned.Runs.Single(r => r is { Step: "Comment", AgentName: "Robust Planner" });
        var revisionBrief = await BriefOfAsync(bo, revision.RunId);
        var planReport = await ReportOnAsync(issue, "Plan");

        Assert.Equal((1, "Finished: agreed", "Lead"), (revision.Round, revision.EndedAs, revision.AgentName));
        Assert.Equal("Finished: objects", robustComment.EndedAs);
        Assert.Contains("## Revising the plan, round 1 of 2", revisionBrief);
        Assert.Contains($"- the Robust Planner objects, in the Contribution of Run {robustComment.RunId}", revisionBrief);
        var end = Assert.Single(planned.PhaseEnds, e => e.Phase == "Plan");
        Assert.Equal((revision.RunId, "planned", false), (end.RunId, end.Outcome, end.RanOutOfRounds));
        Assert.Equal(revision.RunId, planned.Waiting!.WaitId);
        Assert.StartsWith("### Plan · AGREED-1", planReport.Body);
    }

    [Fact]
    public async Task A_Discussion_that_runs_out_of_rounds_takes_its_last_revision_to_the_Gate_marked_so_with_the_objections_open()
    {
        const long issue = 210;
        var (cy, _) = await UserWithARunnerAsync(FakeGitHub.Cy, "Cy's key", runsAtOnce: 3);
        var project = await ProjectAsync("ROUNDS", "sofa-rounds", new() { ["Triage"] = "STUB: outcome full" }, specGate: "Auto");
        await ChangeAgentAsync(project, "Experience Planner", "STUB: outcome objects");
        await ChangeAgentAsync(project, "Lead", "STUB: outcome revised");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-rounds", FakeGitHub.Cy);
        var planned = await WorkItemUntilAsync(cy, project, "ROUNDS-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var inTheInbox = await InboxUntilAsync(cy, items => items.SingleOrDefault(i => i.Kind == "Approval" && i.WorkItemKey == "ROUNDS-1"));
        var revisions = planned.Runs.Where(r => r.Step == "Revision").ToList();
        var lastRevisionBrief = await BriefOfAsync(cy, revisions[^1].RunId);
        var secondRoundRead = WorkItemReadIn(await _runs.WholeTranscriptAsync(cy,
            planned.Runs.Single(r => r is { Step: "Comment", Round: 2, AgentName: "Simplest Planner" }).RunId));

        Assert.Equal([1, 2], revisions.Select(r => r.Round));
        Assert.All(revisions, revision => Assert.Equal("Finished: revised", revision.EndedAs));
        Assert.Equal(6, planned.Runs.Count(r => r.Step == "Comment"));
        Assert.Contains("This is the Discussion's last round", lastRevisionBrief);
        Assert.Contains($"the revision of round 1 by the Lead (Run {revisions[0].RunId})", secondRoundRead);
        var end = Assert.Single(planned.PhaseEnds, e => e.Phase == "Plan");
        Assert.Equal((revisions[^1].RunId, true), (end.RunId, end.RanOutOfRounds));
        const string why = "Its Plan waits for a User's approval, its Discussion having run out of rounds with 1 objection open.";
        Assert.Equal(why, planned.Waiting!.Why);
        Assert.Equal(why, inTheInbox.Detail);
    }

    [Fact]
    public async Task A_Plan_lowered_to_two_Planners_and_no_Discussion_rounds_plans_the_next_Request_that_way()
    {
        const long issue = 240;
        var (fen, _) = await UserWithARunnerAsync(FakeGitHub.Fen, "Fen's key", runsAtOnce: 3);
        var project = await ProjectAsync("LOWERED", "sofa-lowered", new() { ["Triage"] = "STUB: outcome full" }, specGate: "Auto");
        Guid Named(string name) =>
            project.GetProperty("agents").EnumerateArray().Single(a => a.GetProperty("name").GetString() == name).GetProperty("id").GetGuid();
        List<Guid> planners = [Named("Simplest Planner"), Named("Robust Planner")];
        using (var ada = await sofa.AdaSignedInAsync(Cancellation))
        {
            await TestProjects.ChangePhaseAsync(ada, (await sofa.SetUp).FirstUser.WorkspaceId, project, "Plan", panel: planners, discussionRounds: 0);
        }

        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-lowered", FakeGitHub.Fen);
        var planned = await WorkItemUntilAsync(fen, project, "LOWERED-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var synthesis = planned.Runs.Single(r => r.Step == "Synthesis");

        Assert.Equal(["Simplest Planner", "Robust Planner"], planned.Runs.Where(r => r.Step == "Panel").Select(r => r.AgentName));
        Assert.DoesNotContain(planned.Runs, r => r.Step is "Comment" or "Revision");
        var end = Assert.Single(planned.PhaseEnds, e => e.Phase == "Plan");
        Assert.Equal((synthesis.RunId, false), (end.RunId, end.RanOutOfRounds));
        Assert.Equal(synthesis.RunId, planned.Waiting!.WaitId);
    }

    [Fact]
    public async Task A_Synthesis_of_plans_too_large_to_read_at_once_reads_the_Work_Item_in_parts_and_reads_every_plan()
    {
        const long issue = 260;
        var (ivo, _) = await UserWithARunnerAsync(FakeGitHub.Ivo, "Ivo's key", runsAtOnce: 3);
        var project = await ProjectAsync("PARTS", "sofa-parts", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = "STUB: contribute 15 KB",
        }, specGate: "Auto");
        using (var ada = await sofa.AdaSignedInAsync(Cancellation))
        {
            await TestProjects.ChangePhaseAsync(ada, (await sofa.SetUp).FirstUser.WorkspaceId, project, "Plan", discussionRounds: 0);
        }

        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-parts", FakeGitHub.Ivo);
        var planned = await WorkItemUntilAsync(ivo, project, "PARTS-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var synthesis = planned.Runs.Single(r => r.Step == "Synthesis");
        var said = (await _runs.WholeTranscriptAsync(ivo, synthesis.RunId))
            .Single(e => e.Role == "System" && e.Text?.StartsWith("stub_read_work_item: ", StringComparison.Ordinal) == true).Text!;
        var read = JsonSerializer.Deserialize<WorkItemReadByTheStub>(said["stub_read_work_item: ".Length..], new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.True(read.Parts >= 2, $"The Synthesis read the Work Item in {read.Parts} part(s).");
        Assert.InRange(read.LongestPart, 1, 30_000);
        Assert.Equal(["Experience Planner", "Robust Planner", "Simplest Planner"], read.Panel.Order());
        Assert.Equal(3, read.LongContributionsEnded);
    }

    private sealed record WorkItemReadByTheStub(int Parts, int LongestPart, List<string> Panel, int LongContributionsEnded);

    [Fact]
    public async Task A_Review_settles_a_fix_a_follow_up_and_a_dismissal_and_the_fix_round_comes_back_clean()
    {
        const long issue = 220;
        var (di, _) = await UserWithARunnerAsync(FakeGitHub.Di, "Di's key", runsAtOnce: 3);
        var project = await ProjectAsync("REVIEW", "sofa-review", new() { ["Triage"] = "STUB: outcome small" });
        await ChangeAgentAsync(project, "Correctness Reviewer", "STUB: find once blocking Null tag crashes the filter\nSTUB: find once Rename the helper");
        await ChangeAgentAsync(project, "Standards Reviewer", "STUB: find once Tests not in the Project's style");
        await ChangeAgentAsync(project, "Lead", "STUB: settle Null as fix\nSTUB: settle Rename as follow-up\nSTUB: settle Tests as dismiss");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-review", FakeGitHub.Di);
        var reviewed = await WorkItemUntilAsync(di, project, "REVIEW-1",
            w => w.State == "AwaitsPullRequest" && w.Findings.Any(f => f.FollowUpUrl is not null));
        var findings = reviewed.Findings.ToDictionary(f => f.Title);
        var nullTag = findings["Null tag crashes the filter"];
        var rename = findings["Rename the helper"];
        var testsStyle = findings["Tests not in the Project's style"];
        var reviewRuns = reviewed.Runs.Where(r => r.Phase == "Review").ToList();
        var triage = Assert.Single(reviewRuns, r => r.Step == "Triage");
        var fixRound = reviewed.Runs.Last(r => r.Phase == "Implement");
        var triageBrief = await BriefOfAsync(di, triage.RunId);
        var fixBrief = await BriefOfAsync(di, fixRound.RunId);
        var secondRoundBrief = await BriefOfAsync(di, reviewRuns.Last(r => r.Step == "Panel").RunId);
        var followUp = Assert.Single(sofa.GitHub.FiledIssuesMentioning($"https://github.com/{Demo}/issues/{issue}"));
        var reviewReport = await EventuallyAsync(async () =>
            await ReportOnAsync(issue, "Review") is { } report && report.Body.Contains(followUp.Url, StringComparison.Ordinal) ? report : null);

        Assert.Equal(["Triage", "Plan", "Implement", "Review", "Review", "Review", "Implement", "Review", "Review"], reviewed.Runs.Select(r => r.Phase));
        Assert.Equal([1, 1, 1, 2, 2], reviewRuns.Select(r => r.Round));
        Assert.Equal(["Correctness Reviewer", "Standards Reviewer", "Lead", "Correctness Reviewer", "Standards Reviewer"], reviewRuns.Select(r => r.AgentName));
        Assert.Equal((1, "Finished: settled"), (triage.Round, triage.EndedAs));
        Assert.Equal(3, reviewed.Findings.Count);
        Assert.Equal(("Fix", 1, "Correctness Reviewer", true, "README.md"), (nullTag.SettledAs, nullTag.FixRound, nullTag.ReviewerName, nullTag.Blocking, nullTag.File));
        Assert.Equal(("FollowUp", followUp.Url), (rename.SettledAs, rename.FollowUpUrl));
        Assert.Equal(("Dismiss", "Standards Reviewer", "The stub settled it so."), (testsStyle.SettledAs, testsStyle.ReviewerName, testsStyle.Reason));
        Assert.Contains($"### Finding {nullTag.Number}: Null tag crashes the filter", triageBrief);
        Assert.Contains("## Fixing the Review's Findings, fix round 1 of 2", fixBrief);
        Assert.Contains("Null tag crashes the filter", fixBrief);
        Assert.DoesNotContain("Rename the helper", fixBrief);
        Assert.Contains("## Findings of earlier rounds", secondRoundBrief);
        Assert.Equal(("Rename the helper", 0), (followUp.Title, followUp.Labels.Count));
        Assert.Contains("A follow-up of https://github.com/acme/demo/issues/220, from the Review of REVIEW-1.", followUp.Body);
        Assert.Contains("/projects/REVIEW/work-items/REVIEW-1", followUp.Body);
        Assert.StartsWith("### Review · REVIEW-1", reviewReport.Body);
        Assert.Contains("Review made 1 Finding a follow-up", reviewReport.Body);
        Assert.Single(sofa.GitHub.CommentsOn(Demo, issue), c => c.Body.StartsWith("### Implement · ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_Review_past_its_fix_round_limit_waits_in_the_Inbox_and_leaving_it_as_is_files_its_open_fix_as_a_follow_up()
    {
        const long issue = 230;
        var (ed, _) = await UserWithARunnerAsync(FakeGitHub.Ed, "Ed's key", runsAtOnce: 3);
        var project = await ProjectAsync("LIMIT", "sofa-limit", new() { ["Triage"] = "STUB: outcome small" });
        await ChangeAgentAsync(project, "Correctness Reviewer", "STUB: find blocking Still broken");
        await ChangeAgentAsync(project, "Lead", "STUB: settle Still as fix");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-limit", FakeGitHub.Ed);
        var outOfRounds = await WorkItemUntilAsync(ed, project, "LIMIT-1", w => w.Waiting?.Kind == "FixRoundsRunOut");
        var inTheInbox = await InboxUntilAsync(ed, items => items.SingleOrDefault(i => i.Kind == "FixRoundsRunOut" && i.WorkItemKey == "LIMIT-1"));
        var waitingReport = await ReportOnAsync(issue, "Review");
        using var leaving = await DecideAsync(ed, project, "LIMIT-1", "review/leaving-as-is", new { });
        var leftAsIs = await WorkItemUntilAsync(ed, project, "LIMIT-1", w => w.State == "AwaitsPullRequest" && w.Findings.Any(f => f.FollowUpUrl is not null));
        var followUp = Assert.Single(sofa.GitHub.FiledIssuesMentioning($"https://github.com/{Demo}/issues/{issue}"));
        var inboxOnceLeft = await InboxUntilAsync(ed, items => items.Any(i => i.WorkItemKey == "LIMIT-1") ? null : items);

        Assert.Equal("AwaitsUser", outOfRounds.State);
        const string why = "Its Review left 1 fix open after 2 fix rounds, its limit: give it one more round, or leave it as is as a follow-up.";
        Assert.Equal(why, outOfRounds.Waiting!.Why);
        Assert.Equal(why, inTheInbox.Detail);
        Assert.Equal(3, outOfRounds.Runs.Count(r => r.Phase == "Implement"));
        Assert.Equal([1, 2, 3], outOfRounds.Runs.Where(r => r.Step == "Triage").Select(r => r.Round));
        Assert.Equal([1, 2, null], outOfRounds.Findings.OrderBy(f => f.Number).Select(f => f.FixRound));
        Assert.Contains("Review waits for a User", waitingReport.Body);
        Assert.Equal(HttpStatusCode.OK, leaving.StatusCode);
        var lastFinding = leftAsIs.Findings.Single(f => f.Number == 3);
        Assert.Equal(("FollowUp", followUp.Url), (lastFinding.SettledAs, lastFinding.FollowUpUrl));
        Assert.StartsWith("Left as is by a User after 2 fix rounds.", lastFinding.Reason);
        Assert.Equal("Still broken", followUp.Title);
        Assert.DoesNotContain(inboxOnceLeft, i => i.WorkItemKey == "LIMIT-1");
    }

    [Fact]
    public async Task A_Review_given_one_fix_round_tells_its_Builder_so_and_waits_in_the_Inbox_at_its_next_fix()
    {
        const long issue = 250;
        var (gil, _) = await UserWithARunnerAsync(FakeGitHub.Gil, "Gil's key", runsAtOnce: 3);
        var project = await ProjectAsync("ONEFIX", "sofa-one-fix", new() { ["Triage"] = "STUB: outcome small" });
        using (var ada = await sofa.AdaSignedInAsync(Cancellation))
        {
            await TestProjects.ChangePhaseAsync(ada, (await sofa.SetUp).FirstUser.WorkspaceId, project, "Review", fixRounds: 1);
        }

        await ChangeAgentAsync(project, "Correctness Reviewer", "STUB: find blocking Still broken");
        await ChangeAgentAsync(project, "Lead", "STUB: settle Still as fix");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-one-fix", FakeGitHub.Gil);
        var outOfRounds = await WorkItemUntilAsync(gil, project, "ONEFIX-1", w => w.Waiting?.Kind == "FixRoundsRunOut");
        var fixBrief = await BriefOfAsync(gil, outOfRounds.Runs.Where(r => r.Phase == "Implement").Last().RunId);

        Assert.Equal(2, outOfRounds.Runs.Count(r => r.Phase == "Implement"));
        Assert.Contains("fix round 1 of 1", fixBrief);
        Assert.Equal("Its Review left 1 fix open after 1 fix round, its limit: give it one more round, or leave it as is as a follow-up.",
            outOfRounds.Waiting!.Why);
    }

    private async Task<(List<TestRuns.Run> Panel, TestRuns.Run Synthesis, string LastPlannerRead)> PlannedByAPanelAsync(
        WebClientSignIn user, string key, string label, long issue)
    {
        var project = await ProjectAsync(key, label, new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = "STUB: take 6s",
        }, specGate: "Auto");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list with a filter", "Sort by name, filter by tag.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list with a filter", label, _accountsOf[user]);
        var planned = await WorkItemUntilAsync(user, project, $"{key}-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var panelRuns = planned.Runs.Where(r => r is { Phase: "Plan", Step: "Panel" }).ToList();
        var synthesisRun = planned.Runs.Single(r => r is { Phase: "Plan", Step: "Synthesis" });
        var panel = new List<TestRuns.Run>();
        foreach (var run in panelRuns)
        {
            panel.Add(await _runs.UntilAsync(user, run.RunId, r => r.State == "Finished"));
        }

        var synthesis = await _runs.UntilAsync(user, synthesisRun.RunId, r => r.State == "Finished");
        var lastPlanner = panel.OrderBy(r => r.StartedAt).Last();
        var lastPlannerRead = WorkItemReadIn(await _runs.WholeTranscriptAsync(user, lastPlanner.Id));
        var synthesisRead = WorkItemReadIn(await _runs.WholeTranscriptAsync(user, synthesis.Id));
        var synthesisBrief = await BriefOfAsync(user, synthesis.Id);
        var planReport = await ReportOnAsync(issue, "Plan");

        Assert.Equal(["Simplest Planner", "Robust Planner", "Experience Planner"], panelRuns.Select(r => r.AgentName));
        Assert.Equal("Lead", synthesisRun.AgentName);
        Assert.Equal(synthesisRun.RunId, planned.Waiting!.WaitId);
        Assert.Equal(synthesisRun.RunId, planned.PhaseEnds.Single(e => e.Phase == "Plan").RunId);
        Assert.Contains("## Synthesising the Panel's plans", synthesisBrief);
        Assert.All(panelRuns, run => Assert.Contains($"plan, the Contribution of Run {run.RunId}", synthesisBrief));
        Assert.Equal(3, synthesisRead.Split("on its Panel by the").Length - 1);
        Assert.StartsWith($"### Plan · {key}-1", planReport.Body);
        return (panel, synthesis, lastPlannerRead);
    }

    private static string WorkItemReadIn(List<TestRuns.TranscriptEntry> transcript) =>
        transcript.First(e => (e.ToolResult ?? "").Contains("## Contributions of earlier Runs", StringComparison.Ordinal)).ToolResult!;

    private async Task ChangeAgentAsync(JsonElement project, string name, string instructions)
    {
        var workspaceId = (await sofa.SetUp).FirstUser.WorkspaceId;
        var key = project.GetProperty("key").GetString();
        var agent = project.GetProperty("agents").EnumerateArray().Single(a => a.GetProperty("name").GetString() == name);
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var changed = await ada.SendAsync(HttpMethod.Put, $"/api/workspaces/{workspaceId}/projects/{key}/agents/{agent.GetProperty("id").GetGuid()}", new
        {
            role = agent.GetProperty("role").GetString(),
            instructions,
            vendor = agent.GetProperty("vendor").GetString(),
            model = agent.GetProperty("model").GetString(),
        }, Cancellation);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
    }

    private async Task<(WebClientSignIn User, Guid UserId)> UserWithARunnerAsync(GitHubAccountOnFake account, string runnerName, int runsAtOnce = 3)
    {
        var (user, userId) = await _runs.UserOfTheirOwnAsync(account);
        await RunnerOnceAsync(user, account, runnerName, runsAtOnce);
        _accountsOf[user] = account;
        return (user, userId);
    }

    private readonly Dictionary<WebClientSignIn, GitHubAccountOnFake> _accountsOf = [];

    private static readonly SemaphoreSlim OneRunnerAtATime = new(1, 1);
    private static readonly HashSet<long> HaveARunner = [];

    private async Task RunnerOnceAsync(WebClientSignIn user, GitHubAccountOnFake account, string runnerName, int runsAtOnce)
    {
        await OneRunnerAtATime.WaitAsync(Cancellation);
        try
        {
            if (HaveARunner.Add(account.Id))
            {
                await _runs.AddRunnerAsync(user, "api-key", new { name = runnerName, apiKey = $"sk-ant-api03-{account.Login}-{Guid.NewGuid():N}", runsAtOnce, forTheTeam = false });
            }
        }
        finally
        {
            OneRunnerAtATime.Release();
        }
    }

    private async Task<JsonElement> ProjectAsync(string key, string label, Dictionary<string, string> instructions, string? specGate = null)
    {
        var workspaceId = (await sofa.SetUp).FirstUser.WorkspaceId;
        var project = await TestProjects.CreateAsync(sofa, key, label, keepsIssueState: true, holdsAfterTriage: false);
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        if (specGate is not null)
        {
            project = await TestProjects.ChangePhaseAsync(ada, workspaceId, project, "Spec", gate: specGate);
        }

        foreach (var (phase, said) in instructions)
        {
            project = await TestProjects.ChangePhaseAsync(ada, workspaceId, project, phase, instructions: said);
        }

        await ProjectForRuns.RegisteredAsync(ada, workspaceId, key, Cancellation);
        var projectId = project.GetProperty("id").GetGuid();
        await EventuallyAsync(async () => await IntakeKnowsAsync(projectId) ? true : (bool?)null);
        return project;
    }

    private async Task<WorkItem> WorkItemUntilAsync(WebClientSignIn user, JsonElement project, string key, Func<WorkItem, bool> until)
    {
        WorkItem? last = null;
        try
        {
            return await EventuallyAsync(async () =>
            {
                using var read = await user.GetWithTokenAsync(
                    $"{await _runs.WorkspaceApiAsync()}/projects/{project.GetProperty("key").GetString()}/work-items/{key}", Cancellation);
                last = read.StatusCode == HttpStatusCode.OK ? await read.Content.ReadFromJsonAsync<WorkItem>(Cancellation) : last;
                return last is not null && until(last) ? last : null;
            });
        }
        catch (OperationCanceledException) when (!Cancellation.IsCancellationRequested)
        {
            throw new TimeoutException($"{key} never got there; it was last {last?.State} in {last?.Phase}: {last?.Waiting?.Why}");
        }
    }

    private async Task<HttpResponseMessage> DecideAsync(WebClientSignIn user, JsonElement project, string key, string decision, object body) =>
        await user.PostAsJsonAsync(
            $"{await _runs.WorkspaceApiAsync()}/projects/{project.GetProperty("key").GetString()}/work-items/{key}/{decision}", body, Cancellation);

    private async Task<List<InboxItem>> InboxAsync(WebClientSignIn user)
    {
        using var read = await user.GetWithTokenAsync($"{await _runs.WorkspaceApiAsync()}/inbox", Cancellation);
        read.EnsureSuccessStatusCode();
        return (await read.Content.ReadFromJsonAsync<List<InboxItem>>(Cancellation))!;
    }

    private Task<T> InboxUntilAsync<T>(WebClientSignIn user, Func<List<InboxItem>, T?> until) where T : class =>
        EventuallyAsync(async () => until(await InboxAsync(user)));

    private Task<CommentOnFake> ReportOnAsync(long issue, string phase) =>
        EventuallyAsync(() => Task.FromResult(sofa.GitHub.CommentsOn(Demo, issue)
            .SingleOrDefault(c => c.Body.StartsWith($"### {phase} · ", StringComparison.Ordinal))));

    private async Task<string> BriefOfAsync(WebClientSignIn user, Guid runId)
    {
        using var read = await user.GetWithTokenAsync($"{await _runs.WorkspaceApiAsync()}/runs/{runId}", Cancellation);
        return (await read.Content.ReadFromJsonAsync<RunWithItsBrief>(Cancellation))!.Brief;
    }

    private async Task<byte[]> ScreenshotOfAsync(WebClientSignIn user, Guid runId)
    {
        using var contributionRead = await user.GetWithTokenAsync($"{await _runs.WorkspaceApiAsync()}/runs/{runId}/contribution", Cancellation);
        var contribution = (await contributionRead.Content.ReadFromJsonAsync<Contribution>(Cancellation))!;
        var attachment = Assert.Single(contribution.Attachments);
        using var read = await user.GetWithTokenAsync(
            $"{await _runs.WorkspaceApiAsync()}/runs/{runId}/contribution/attachments/{attachment.Id}", Cancellation);
        return await read.Content.ReadAsByteArrayAsync(Cancellation);
    }

    private async Task<bool> IntakeKnowsAsync(Guid projectId)
    {
        await using var database = new NpgsqlConnection(await sofa.App.GetConnectionStringAsync("sofa", Cancellation));
        await database.OpenAsync(Cancellation);
        await using var query = new NpgsqlCommand("select count(*) from intake.request_bindings where project_id = @id", database);
        query.Parameters.AddWithValue("id", projectId);
        return (long)(await query.ExecuteScalarAsync(Cancellation))! == 1;
    }

    private static async Task<T> EventuallyAsync<T>(Func<Task<T?>> find)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        timeout.CancelAfter(SettlesWithin);
        while (true)
        {
            if (await find() is { } found)
            {
                return found;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250), timeout.Token);
        }
    }

    private sealed record WorkItem(
        Guid Id,
        string Key,
        string State,
        string? Phase,
        string? Track,
        bool TrackChosenByAUser,
        Wait? Waiting,
        List<Question> Questions,
        List<WorkItemRun> Runs,
        List<PhaseEnd> PhaseEnds,
        PullRequest? PullRequest,
        List<Finding> Findings,
        Root? Root = null,
        Part? Part = null,
        List<Child>? Children = null,
        string? IntegrationBranch = null);

    private sealed record Root(string Key, string Title);

    private sealed record Part(int Place, string Covers, List<string> AcceptanceCriteria, List<string> BlockedBy);

    private sealed record Child(string Key, string Title, string State, string? Phase, Wait? Waiting, PullRequest? PullRequest, List<string> BlockedBy);

    private sealed record PlannedChild(string Title, string Covers, List<string>? AcceptanceCriteria, List<int>? BlockedBy);

    private sealed record Finding(
        int Number, int Round, string Title, string? ReviewerName, bool Blocking, string? File, string? SettledAs, string? Reason, int? FixRound, string? FollowUpUrl);

    private sealed record Wait(Guid WaitId, string Kind, string Why, bool MayGoOnWithoutIt);

    private sealed record Question(Guid Id, string Text, string? Answer);

    private sealed record WorkItemRun(
        Guid RunId, string Phase, string? EndedAs, Guid? RetryOf, string Step, string? AgentName, bool GoneOnWithout, int Round);

    private sealed record PhaseEnd(
        Guid RunId, string Phase, string Gate, string Standing, string? Comment, string Outcome, bool RanOutOfRounds, List<PlannedChild>? Children = null);

    private sealed record PullRequest(long Number, string Url, string State);

    private sealed record InboxItem(Guid Id, string Kind, string? WorkItemKey, string Title, string Detail, string Url);

    private sealed record RunWithItsBrief(Guid Id, string Brief);

    private sealed record Contribution(List<Attachment> Attachments);

    private sealed record Attachment(Guid Id, string Name);
}
