using System.Net;
using System.Net.Http.Json;
using Sofa.Contracts;
using Sofa.Contracts.Flow;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class TrackTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;
    private const int TrackChangesAtOnce = 12;

    private readonly TestRuns _runs = new(sofa);
    private readonly TestFlows _flows = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_User_changes_the_Track_and_answers_in_Sofa_which_settles_the_Question_on_the_issue_and_shows_live()
    {
        const long issue = 120;
        var (lee, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Lee, "Lee's key");
        var project = await _flows.ProjectAsync("LIVE", "sofa-live", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Spec"] = $"STUB: ask once {TheQuestion}",
        });
        await using var live = await LiveUpdates.ConnectAsync(sofa, lee, (await sofa.SetUp).FirstUser.WorkspaceId, Cancellation);
        sofa.GitHub.Write(Demo, issue, "Add a dark mode toggle", "A toggle in the header.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a dark mode toggle", "sofa-live", FakeGitHub.Lee);
        var asking = await _flows.WorkItemUntilAsync(lee, project, "LIVE-1", w => w.State == "AwaitsAnswer");
        var question = Assert.Single(asking.Questions);
        var inTheInbox = await _flows.InboxUntilAsync(lee, items => items.SingleOrDefault(i => i.Kind == "Question" && i.WorkItemKey == "LIVE-1"));
        await EventuallyAsync(() => Task.FromResult(sofa.GitHub.CommentsOn(Demo, issue).SingleOrDefault(c => c.Body.StartsWith("### Question from Spec · LIVE-1", StringComparison.Ordinal))));
        using var changingTheTrack = await lee.SendAsync(HttpMethod.Put,
            $"{await _runs.WorkspaceApiAsync()}/projects/LIVE/work-items/LIVE-1/track", new { track = "Small" }, Cancellation);
        var onTheSmallTrack = await changingTheTrack.Content.ReadFromJsonAsync<WorkItem>(Cancellation);

        using var answering = await _flows.DecideAsync(lee, project, "LIVE-1", $"questions/{question.Id}/answer", new { answer = TheAnswer });
        var specified = await _flows.WorkItemUntilAsync(lee, project, "LIVE-1", w => w is { State: "AwaitsApproval", Phase: "Spec" });
        var settledOnTheIssue = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.CommentsOn(Demo, issue)
            .SingleOrDefault(c => c.Body.StartsWith("### Question from Spec · LIVE-1", StringComparison.Ordinal) && c.Body.Contains("Answered in Sofa", StringComparison.Ordinal))));
        await GitHubWebhooks.CommentedAsync(sofa, Demo, issue, sofa.GitHub.NextCommentId(), "No, keep it light.", FakeGitHub.Lee);
        await _flows.DecideAsync(lee, project, "LIVE-1", "phases/Spec/approval", new { });
        var implementing = await _flows.WorkItemUntilAsync(lee, project, "LIVE-1", w => w.State == "AwaitsPullRequest");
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
    public async Task Track_changes_racing_on_one_Work_Item_are_retried_after_their_conflict_and_each_tells_of_its_change_once()
    {
        const long issue = 370;
        var (dee, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Dee, "Dee's key");
        var project = await _flows.ProjectAsync("RACE", "sofa-race", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Spec"] = $"STUB: ask once {TheQuestion}",
        });
        await using var live = await LiveUpdates.ConnectAsync(sofa, dee, (await sofa.SetUp).FirstUser.WorkspaceId, Cancellation);
        sofa.GitHub.Write(Demo, issue, "Add a dark mode toggle", "A toggle in the header.");
        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a dark mode toggle", "sofa-race", FakeGitHub.Dee);
        await _flows.WorkItemUntilAsync(dee, project, "RACE-1", w => w.State == "AwaitsAnswer");
        await EventuallyAsync(() => Task.FromResult(sofa.GitHub.CommentsOn(Demo, issue)
            .SingleOrDefault(c => c.Body.StartsWith("### Question from Spec · RACE-1", StringComparison.Ordinal))));
        var heardBefore = ChangesHeardOf(live, "RACE-1");

        var changes = await Task.WhenAll(Enumerable.Range(0, TrackChangesAtOnce).Select(async change =>
        {
            using var changing = await dee.SendAsync(HttpMethod.Put, $"{await _runs.WorkspaceApiAsync()}/projects/RACE/work-items/RACE-1/track",
                new { track = change % 2 == 0 ? "Small" : "Full" }, Cancellation);
            return changing.StatusCode;
        }));
        var conflict = await _runs.LoggedByAsync(SofaServices.Flow,
            line => line.Contains($"Failed to process message {typeof(ChangeTrack).FullName}", StringComparison.Ordinal));
        using var lastChange = await dee.SendAsync(HttpMethod.Put, $"{await _runs.WorkspaceApiAsync()}/projects/RACE/work-items/RACE-1/track",
            new { track = "Small" }, Cancellation);
        var heard = await EventuallyAsync(() => Task.FromResult(
            ChangesHeardOf(live, "RACE-1") - heardBefore is var count and > TrackChangesAtOnce ? (int?)count : null));
        var changed = await _flows.WorkItemUntilAsync(dee, project, "RACE-1", w => w.Track == "Small");

        Assert.All(changes, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.NotEmpty(conflict);
        Assert.Equal(TrackChangesAtOnce + 1, heard);
        Assert.True(changed.TrackChosenByAUser);
    }

    private static int ChangesHeardOf(LiveUpdates live, string workItemKey) =>
        live.Heard.Count(h => h.Message == "workItemChanged" && h.Said.GetProperty("workItemKey").GetString() == workItemKey);
}
