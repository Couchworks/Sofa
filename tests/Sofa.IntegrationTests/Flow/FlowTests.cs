using System.Net;
using System.Net.Http.Json;
using Sofa.Contracts;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class FlowTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];

    private readonly TestRuns _runs = new(sofa);
    private readonly TestFlows _flows = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_labelled_issue_goes_through_Triage_Spec_with_a_Question_Plan_and_Implement_and_merging_its_pull_request_finishes_it()
    {
        const long issue = 90;
        var (rae, raeId) = await _flows.UserWithARunnerAsync(FakeGitHub.Rae, "Rae's key");
        var project = await _flows.ProjectAsync("FLOW", "sofa-flow", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Spec"] = $"STUB: ask once {TheQuestion}",
            ["Implement"] = "STUB: attach a screenshot",
        });
        sofa.GitHub.Write(Demo, issue, "Add a dark mode toggle", "A toggle in the header.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a dark mode toggle", "sofa-flow", FakeGitHub.Rae);
        var asking = await _flows.WorkItemUntilAsync(rae, project, "FLOW-1", w => w.State == "AwaitsAnswer");
        var question = Assert.Single(asking.Questions);
        var questionInTheInbox = await _flows.InboxUntilAsync(rae, items => items.SingleOrDefault(i => i.Kind == "Question" && i.Title.StartsWith("FLOW-1", StringComparison.Ordinal)));
        var questionOnTheIssue = await EventuallyAsync(() =>
            Task.FromResult(sofa.GitHub.CommentsOn(Demo, issue).SingleOrDefault(c => c.Body.StartsWith("### Question from Spec · FLOW-1", StringComparison.Ordinal))));

        await GitHubWebhooks.CommentedAsync(sofa, Demo, issue, sofa.GitHub.NextCommentId(), TheAnswer, FakeGitHub.Rae);
        var specified = await _flows.WorkItemUntilAsync(rae, project, "FLOW-1", w => w is { State: "AwaitsApproval", Phase: "Spec" });
        var specReport = await _flows.ReportOnAsync(issue, "Spec");
        var inboxWhileTheSpecWaits = await _flows.InboxUntilAsync(rae, items =>
            items.Any(i => i.Kind == "Approval") && !items.Any(i => i.Kind == "Question" && i.Title.StartsWith("FLOW-1", StringComparison.Ordinal)) ? items : null);
        var specRun = specified.Runs.Last(r => r.Phase == "Spec");
        var specTranscript = await _runs.WholeTranscriptAsync(rae, specRun.RunId);

        var approvingTheSpec = await _flows.DecideAsync(rae, project, "FLOW-1", "phases/Spec/approval", new { });
        var planned = await _flows.WorkItemUntilAsync(rae, project, "FLOW-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var sendingThePlanBack = await _flows.DecideAsync(rae, project, "FLOW-1", "phases/Plan/sending-back", new { comment = "Keep the toggle in the header." });
        var replanned = await _flows.WorkItemUntilAsync(rae, project, "FLOW-1",
            w => w is { State: "AwaitsApproval", Phase: "Plan" } && w.Runs.Count(r => r.Phase == "Plan") == 8);
        var replanTranscript = await _runs.WholeTranscriptAsync(rae, replanned.Runs.Last(r => r.Phase == "Plan").RunId);
        var planReport = await EventuallyAsync(async () => await _flows.ReportOnAsync(issue, "Plan") is { Edits: 1 } edited ? edited : null);

        await _flows.DecideAsync(rae, project, "FLOW-1", "phases/Plan/approval", new { });
        var implemented = await _flows.WorkItemUntilAsync(rae, project, "FLOW-1", w => w.State == "AwaitsPullRequest");
        var implementRun = implemented.Runs.Single(r => r.Phase == "Implement");
        var implementDetails = await _runs.UntilAsync(rae, implementRun.RunId, r => r.State == "Finished");
        var brief = await _flows.BriefOfAsync(rae, implementRun.RunId);
        var screenshot = await ScreenshotOfAsync(rae, implementRun.RunId);
        var implementReport = await _flows.ReportOnAsync(issue, "Implement");

        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 91, "opened", "FLOW-1: Add a dark mode toggle", "sofa/FLOW-1");
        await _flows.WorkItemUntilAsync(rae, project, "FLOW-1", w => w.PullRequest?.State == "Open");
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 91, "closed", "FLOW-1: Add a dark mode toggle", "sofa/FLOW-1", merged: true,
            mergedBy: FakeGitHub.Rae);
        var done = await _flows.WorkItemUntilAsync(rae, project, "FLOW-1", w => w.State == "Done");
        var lastReport = await _flows.ReportOnAsync(issue, "Merged");
        await EventuallyAsync(() => Task.FromResult(sofa.GitHub.ChangesOf(Demo, issue).Contains("closed as completed") ? true : (bool?)null));
        var inboxOnceDone = await _flows.InboxUntilAsync(rae, items => items.Any(i => i.Title.StartsWith("FLOW-1", StringComparison.Ordinal)) ? null : items);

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
        Assert.StartsWith("https://github.com/acme/demo/pull/91 is merged, so FLOW-1 is done, Accepted by Rae.", lastReport.Body["### Merged · FLOW-1\n\n".Length..]);
        Assert.Equal(0, (await _flows.ReportOnAsync(issue, "Implement")).Edits);
        Assert.Equal(["+sofa: triage", "-sofa: triage", "+sofa: spec", "-sofa: spec", "+sofa: plan", "-sofa: plan", "+sofa: implement", "-sofa: implement", "+sofa: review", "-sofa: review", "+sofa: validate", "-sofa: validate", "closed as completed"],
            sofa.GitHub.ChangesOf(Demo, issue));
        Assert.DoesNotContain(inboxOnceDone, i => i.Title.StartsWith("FLOW-1", StringComparison.Ordinal));
    }

    [Fact]
    public async Task On_the_Small_Track_Spec_is_skipped_the_plan_is_left_Unverified_and_a_pull_request_closed_unmerged_waits_in_the_Inbox()
    {
        const long issue = 95;
        var (sam, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Sam, "Sam's key");
        var project = await _flows.ProjectAsync("SMALL", "sofa-small", new() { ["Triage"] = "STUB: outcome small" });
        sofa.GitHub.Write(Demo, issue, "Fix the typo in the header", "It says Sofaa.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Fix the typo in the header", "sofa-small", FakeGitHub.Sam);
        var implemented = await _flows.WorkItemUntilAsync(sam, project, "SMALL-1", w => w.State == "AwaitsPullRequest");
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 96, "opened", "SMALL-1: Fix the typo", "sofa/SMALL-1");
        await _flows.WorkItemUntilAsync(sam, project, "SMALL-1", w => w.PullRequest?.State == "Open");
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 96, "closed", "SMALL-1: Fix the typo", "sofa/SMALL-1");
        var closed = await _flows.WorkItemUntilAsync(sam, project, "SMALL-1", w => w.State == "AwaitsUser");
        var waiting = await _flows.InboxUntilAsync(sam, items => items.SingleOrDefault(i => i.Kind == "PullRequestClosedUnmerged"));
        var lookedAt = await _flows.DecideAsync(sam, project, "SMALL-1", "phases/Plan/approval", new { });
        var verified = await _flows.WorkItemUntilAsync(sam, project, "SMALL-1", w => w.PhaseEnds.Any(e => e is { Phase: "Plan", Standing: "Verified" }));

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
        var (vic, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Vic, "Vic's key");
        var project = await _flows.ProjectAsync("BASE", "sofa-base", new() { ["Triage"] = "STUB: outcome small" });
        sofa.GitHub.Write(Demo, issue, "Fix the footer's link", "It points at the old site.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Fix the footer's link", "sofa-base", FakeGitHub.Vic);
        await _flows.WorkItemUntilAsync(vic, project, "BASE-1", w => w.State == "AwaitsPullRequest");
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 141, "opened", "BASE-1: Fix the link", "sofa/BASE-1", baseBranch: "release");
        await _flows.WorkItemUntilAsync(vic, project, "BASE-1", w => w.PullRequest is { Number: 141, State: "Open" });
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 141, "closed", "BASE-1: Fix the link", "sofa/BASE-1", merged: true, baseBranch: "release");
        var mergedElsewhere = await _flows.WorkItemUntilAsync(vic, project, "BASE-1", w => w.PullRequest?.State == "Merged");
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 142, "opened", "BASE-1: Fix the link on main", "sofa/BASE-1");
        await _flows.WorkItemUntilAsync(vic, project, "BASE-1", w => w.PullRequest is { Number: 142, State: "Open" });
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 142, "closed", "BASE-1: Fix the link on main", "sofa/BASE-1", merged: true);
        var done = await _flows.WorkItemUntilAsync(vic, project, "BASE-1", w => w.State == "Done");

        Assert.Equal(("AwaitsPullRequest", 141L), (mergedElsewhere.State, mergedElsewhere.PullRequest!.Number));
        Assert.Equal(142L, done.PullRequest!.Number);
    }

    [Fact]
    public async Task A_Users_Retry_of_a_Run_gone_wrong_shows_on_the_Work_Item_at_once()
    {
        const long issue = 130;
        var (noa, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Noa, "Noa's key");
        var project = await _flows.ProjectAsync("RETRY", "sofa-retry", new() { ["Triage"] = "STUB: hang" });
        sofa.GitHub.Write(Demo, issue, "Something that hangs", "It hangs.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Something that hangs", "sofa-retry", FakeGitHub.Noa);
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var running = await _flows.WorkItemUntilAsync(noa, project, "RETRY-1", w => w.State == "Running" && w.Runs.Count == attempt);
            var runId = running.Runs.Last().RunId;
            await _runs.RunningContainerAsync(noa, runId);
            await StubWorker.KillAsync(runId, Cancellation);
        }

        var goneWrong = await _flows.WorkItemUntilAsync(noa, project, "RETRY-1", w => w is { State: "AwaitsUser", Waiting.Kind: "RunGoneWrong" });
        using var retrying = await noa.PostAsJsonAsync($"{await _runs.WorkspaceApiAsync()}/runs/{goneWrong.Waiting!.WaitId}/retry", null, Cancellation);
        var retry = (await retrying.Content.ReadFromJsonAsync<TestRuns.Run>(Cancellation))!;
        var following = await _flows.WorkItemUntilAsync(noa, project, "RETRY-1", w => w.State == "Running" && w.Runs.Any(r => r.RunId == retry.Id));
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
        var (sam, samId) = await _flows.UserWithARunnerAsync(FakeGitHub.Sam, "Sam's key");

        var runId = await _runs.StartAsync(samId, "Implement", "STUB: take 20s STUB: tell its secrets");
        var refreshed = await _runs.LoggedByAsync(SofaServices.Execution, line => line.Contains($"Refreshed Run {runId}'s Repository token", StringComparison.Ordinal));
        await _runs.UntilAsync(sam, runId, r => r.State == "Finished");
        var transcript = await _runs.WholeTranscriptAsync(sam, runId);

        Assert.Contains("until", refreshed);
        Assert.Contains(transcript, e => e.Text == "GH_TOKEN=[scrubbed] ANTHROPIC_API_KEY=[scrubbed]");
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

    private sealed record Contribution(List<Attachment> Attachments);

    private sealed record Attachment(Guid Id, string Name);
}
