using System.Net;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class ReviewTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;

    private readonly TestFlows _flows = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Review_settles_a_fix_a_follow_up_and_a_dismissal_and_the_fix_round_comes_back_clean()
    {
        const long issue = 220;
        var (di, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Di, "Di's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("REVIEW", "sofa-review", new() { ["Triage"] = "STUB: outcome small" });
        await _flows.ChangeAgentAsync(project, "Correctness Reviewer", "STUB: find once blocking Null tag crashes the filter\nSTUB: find once Rename the helper");
        await _flows.ChangeAgentAsync(project, "Standards Reviewer", "STUB: find once Tests not in the Project's style");
        await _flows.ChangeAgentAsync(project, "Lead", "STUB: settle Null as fix\nSTUB: settle Rename as follow-up\nSTUB: settle Tests as dismiss");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-review", FakeGitHub.Di);
        var reviewed = await _flows.WorkItemUntilAsync(di, project, "REVIEW-1",
            w => w.State == "AwaitsPullRequest" && w.Findings.Any(f => f.FollowUpUrl is not null));
        var findings = reviewed.Findings.ToDictionary(f => f.Title);
        var nullTag = findings["Null tag crashes the filter"];
        var rename = findings["Rename the helper"];
        var testsStyle = findings["Tests not in the Project's style"];
        var reviewRuns = reviewed.Runs.Where(r => r.Phase == "Review").ToList();
        var triage = Assert.Single(reviewRuns, r => r.Step == "Triage");
        var fixRound = reviewed.Runs.Last(r => r.Phase == "Implement");
        var triageBrief = await _flows.BriefOfAsync(di, triage.RunId);
        var fixBrief = await _flows.BriefOfAsync(di, fixRound.RunId);
        var secondRoundBrief = await _flows.BriefOfAsync(di, reviewRuns.Last(r => r.Step == "Panel").RunId);
        var followUp = Assert.Single(sofa.GitHub.FiledIssuesMentioning($"https://github.com/{Demo}/issues/{issue}"));
        var reviewReport = await EventuallyAsync(async () =>
            await _flows.ReportOnAsync(issue, "Review") is { } report && report.Body.Contains(followUp.Url, StringComparison.Ordinal) ? report : null);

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
        var (ed, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Ed, "Ed's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("LIMIT", "sofa-limit", new() { ["Triage"] = "STUB: outcome small" });
        await _flows.ChangeAgentAsync(project, "Correctness Reviewer", "STUB: find blocking Still broken");
        await _flows.ChangeAgentAsync(project, "Lead", "STUB: settle Still as fix");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-limit", FakeGitHub.Ed);
        var outOfRounds = await _flows.WorkItemUntilAsync(ed, project, "LIMIT-1", w => w.Waiting?.Kind == "FixRoundsRunOut");
        var inTheInbox = await _flows.InboxUntilAsync(ed, items => items.SingleOrDefault(i => i.Kind == "FixRoundsRunOut" && i.WorkItemKey == "LIMIT-1"));
        var waitingReport = await _flows.ReportOnAsync(issue, "Review");
        using var leaving = await _flows.DecideAsync(ed, project, "LIMIT-1", "review/leaving-as-is", new { });
        var leftAsIs = await _flows.WorkItemUntilAsync(ed, project, "LIMIT-1", w => w.State == "AwaitsPullRequest" && w.Findings.Any(f => f.FollowUpUrl is not null));
        var followUp = Assert.Single(sofa.GitHub.FiledIssuesMentioning($"https://github.com/{Demo}/issues/{issue}"));
        var inboxOnceLeft = await _flows.InboxUntilAsync(ed, items => items.Any(i => i.WorkItemKey == "LIMIT-1") ? null : items);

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
        var (gil, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Gil, "Gil's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("ONEFIX", "sofa-one-fix", new() { ["Triage"] = "STUB: outcome small" });
        using (var ada = await sofa.AdaSignedInAsync(Cancellation))
        {
            await TestProjects.ChangePhaseAsync(ada, (await sofa.SetUp).FirstUser.WorkspaceId, project, "Review", fixRounds: 1);
        }

        await _flows.ChangeAgentAsync(project, "Correctness Reviewer", "STUB: find blocking Still broken");
        await _flows.ChangeAgentAsync(project, "Lead", "STUB: settle Still as fix");
        sofa.GitHub.Write(Demo, issue, "Add a sortable list", "With a filter.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a sortable list", "sofa-one-fix", FakeGitHub.Gil);
        var outOfRounds = await _flows.WorkItemUntilAsync(gil, project, "ONEFIX-1", w => w.Waiting?.Kind == "FixRoundsRunOut");
        var fixBrief = await _flows.BriefOfAsync(gil, outOfRounds.Runs.Where(r => r.Phase == "Implement").Last().RunId);

        Assert.Equal(2, outOfRounds.Runs.Count(r => r.Phase == "Implement"));
        Assert.Contains("fix round 1 of 1", fixBrief);
        Assert.Equal("Its Review left 1 fix open after 1 fix round, its limit: give it one more round, or leave it as is as a follow-up.",
            outOfRounds.Waiting!.Why);
    }
}
