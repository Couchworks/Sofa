using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class FollowUpTests(SofaApp sofa)
{
    private const string Follow = "acme/follow";

    private readonly TestFlows _flows = new(sofa, Follow);

    [Fact]
    public async Task Under_Autonomous_a_follow_up_runs_as_a_Work_Item_of_its_Request_from_Plan_once_its_root_merged_and_merges_on_its_own()
    {
        const long issue = 2401;
        const long pullRequest = 2402;
        const long followUpPullRequest = 2403;
        const string head = "f0110000000000000000000000000000000000a1";
        const string followUpHead = "f0110000000000000000000000000000000000b2";
        var (dot, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Dot, "Dot's key");
        var project = await _flows.ProjectAsync("FUPA", "sofa-fupa", new() { ["Triage"] = "STUB: outcome small" });
        await _flows.ChangeAgentAsync(project, "Correctness Reviewer", "STUB: find once Rename the helper");
        await _flows.ChangeAgentAsync(project, "Lead", "STUB: settle Rename as follow-up");
        sofa.GitHub.Write(Follow, issue, "Add a theme switch", "A switch between light and dark.");
        await GitHubWebhooks.LabeledAsync(sofa, Follow, issue, "Add a theme switch", "sofa-fupa", FakeGitHub.Dot, ["sofa:autonomous", "sofa-fupa"]);
        await _flows.PullRequestOpenedAsync(dot, project, "FUPA-1", pullRequest, head);

        var waiting = await _flows.WorkItemUntilAsync(dot, project, "FUPA-2", w => w is { State: "Blocked", Phase: "Plan" });
        await sofa.GitHub.MergeAskedAsync(Follow, pullRequest);
        var keptOpen = await EventuallyAsync(() => Task.FromResult(
            sofa.GitHub.PullRequests[(Follow, pullRequest)] is { } opened && !opened.Body.Contains("Closes", StringComparison.Ordinal) ? opened : null));
        sofa.GitHub.Merge(Follow, pullRequest);
        var merged = await _flows.WorkItemUntilAsync(dot, project, "FUPA-1", w => w is { State: "Done", FollowUps.Count: 1 });
        await _flows.PullRequestOpenedAsync(dot, project, "FUPA-2", followUpPullRequest, followUpHead);
        var mergeAsked = await sofa.GitHub.MergeAskedAsync(Follow, followUpPullRequest);
        var closing = await EventuallyAsync(() => Task.FromResult(
            sofa.GitHub.PullRequests[(Follow, followUpPullRequest)] is { } opened && opened.Body.EndsWith($"Closes #{issue}", StringComparison.Ordinal) ? opened : null));
        sofa.GitHub.Merge(Follow, followUpPullRequest);
        var followUp = await _flows.WorkItemUntilAsync(dot, project, "FUPA-2", w => w is { State: "Done", Validation.Standing: "Unverified" });
        var root = await _flows.WorkItemUntilAsync(dot, project, "FUPA-1", w => w.FollowUps is [{ State: "Done" }]);
        var planBrief = await _flows.BriefOfAsync(dot, followUp.Runs.First(r => r.Phase == "Plan").RunId);
        var reviewReport = await _flows.ReportOnAsync(issue, "Review");
        var comments = sofa.GitHub.CommentsOn(Follow, issue);

        Assert.Equal(("FUPA-2", 1), (merged.Findings.Single().FollowUpKey, merged.Findings.Single().Number));
        Assert.Null(merged.Findings.Single().FollowUpUrl);
        Assert.Empty(sofa.GitHub.FiledIssuesMentioning($"https://github.com/{Follow}/issues/{issue}"));
        Assert.Equal(("Small", new FollowsUp("FUPA-1", 1, "Rename the helper")), (waiting.Track, waiting.FollowsUp));
        Assert.DoesNotContain(waiting.Runs, r => r.Phase == "Implement");
        Assert.Equal(["Plan", "Implement", "Review", "Review"], followUp.Runs.Select(r => r.Phase));
        Assert.Contains("## A follow-up of FUPA-1", planBrief);
        Assert.Contains("### Rename the helper", planBrief);
        Assert.Equal((followUpHead, "Autonomous"), (mergeAsked.Sha, followUp.Validation!.Mode));
        Assert.Equal("Adds a theme switch.", keptOpen.Body);
        Assert.EndsWith($"Closes #{issue}", closing.Body);
        Assert.Equal([new FollowUp("FUPA-2", "Rename the helper", "Done", "Validate", "FUPA-1", 1)], root.FollowUps);
        Assert.Empty(followUp.FollowUps!);
        Assert.Contains("Review made 1 Finding a follow-up, made Work Item FUPA-2 of this Request.", reviewReport.Body);
        Assert.Single(comments, c => c.Body.StartsWith("### Plan · FUPA-1", StringComparison.Ordinal));
        Assert.Single(comments, c => c.Body.StartsWith("### Plan · FUPA-2", StringComparison.Ordinal));
        Assert.Equal(2, comments.Count(c => c.Body.StartsWith("### Merged · ", StringComparison.Ordinal)));
    }
}
