using System.Net;
using System.Text.Json;

namespace Sofa.IntegrationTests;

public partial class FlowTests
{
    private const string ThreeChildren = "STUB: child Settings page\nSTUB: child Theme switch\nSTUB: child Font size after 1, 2";

    [Fact]
    public async Task An_approved_plan_makes_its_children_and_their_Blocks_which_are_built_and_reviewed_on_their_own_and_a_blocked_one_starts_once_those_blocking_it_are_merged()
    {
        const long issue = 300;
        var (jun, _) = await UserWithARunnerAsync(FakeGitHub.Jun, "Jun's key", runsAtOnce: 3);
        var project = await ProjectAsync("SPLIT", "sofa-split", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = ThreeChildren,
        }, specGate: "Auto");
        sofa.GitHub.Write(Demo, issue, "Add a settings page", "With a theme switch and a font-size choice.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a settings page", "sofa-split", FakeGitHub.Jun);
        var planned = await WorkItemUntilAsync(jun, project, "SPLIT-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var plan = planned.PhaseEnds.Last(e => e.Phase == "Plan");

        var approving = await DecideAsync(jun, project, "SPLIT-1", "phases/Plan/approval", new { });
        var split = await WorkItemUntilAsync(jun, project, "SPLIT-1",
            w => w.State == "AwaitsChildren" && w.Children is [{ State: "AwaitsPullRequest" }, { State: "AwaitsPullRequest" }, { State: "Blocked" }]);
        var splitReport = await ReportOnAsync(issue, "Split");
        var settingsPage = await WorkItemUntilAsync(jun, project, "SPLIT-2", w => w.State == "AwaitsPullRequest");
        var settingsPageBrief = await BriefOfAsync(jun, settingsPage.Runs.Single(r => r.Phase == "Implement").RunId);
        var settingsPageRead = WorkItemReadIn(await _runs.WholeTranscriptAsync(jun, settingsPage.Runs.Single(r => r.Phase == "Implement").RunId));

        await MergedIntoTheIntegrationBranchAsync(jun, project, issue + 1, "SPLIT-2", "Settings page", "SPLIT-1");
        await WorkItemUntilAsync(jun, project, "SPLIT-2", w => w.State == "Done");
        var withOneBlockerLeft = await WorkItemUntilAsync(jun, project, "SPLIT-4", w => w.State == "Blocked");
        await MergedIntoTheIntegrationBranchAsync(jun, project, issue + 2, "SPLIT-3", "Theme switch", "SPLIT-1");
        var fontSize = await WorkItemUntilAsync(jun, project, "SPLIT-4", w => w.State == "AwaitsPullRequest");
        var rootWhileTheLastChildWaits = await WorkItemUntilAsync(jun, project, "SPLIT-1", w => w.Children![2].State == "AwaitsPullRequest");
        await MergedIntoTheIntegrationBranchAsync(jun, project, issue + 3, "SPLIT-4", "Font size", "SPLIT-1");
        var rootPullRequest = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.PullRequestsOpenedBySofa
            .SingleOrDefault(p => p.HeadBranch == "sofa/SPLIT-1")));
        await WorkItemUntilAsync(jun, project, "SPLIT-1", w => w is { State: "AwaitsPullRequest", PullRequest: not null });
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, rootPullRequest.Number, "closed", rootPullRequest.Title, "sofa/SPLIT-1", merged: true);
        var done = await WorkItemUntilAsync(jun, project, "SPLIT-1", w => w.State == "Done");
        await EventuallyAsync(() => Task.FromResult(sofa.GitHub.ChangesOf(Demo, issue).Contains("closed as completed") ? true : (bool?)null));

        Assert.Equal(["Settings page", "Theme switch", "Font size"], plan.Children!.Select(c => c.Title));
        Assert.Equal([[], [], [1, 2]], plan.Children!.Select(c => c.BlockedBy ?? []));
        Assert.Equal(HttpStatusCode.OK, approving.StatusCode);

        Assert.Equal(["SPLIT-2", "SPLIT-3", "SPLIT-4"], split.Children!.Select(c => c.Key));
        Assert.Equal([[], [], ["SPLIT-2", "SPLIT-3"]], split.Children!.Select(c => c.BlockedBy));
        Assert.Equal("Plan", split.Phase);
        Assert.DoesNotContain(split.Runs, r => r.Phase is "Implement" or "Review");
        Assert.StartsWith("### Split · SPLIT-1", splitReport.Body);
        Assert.Contains("- **SPLIT-4** Font size, once SPLIT-2 and SPLIT-3 are done", splitReport.Body);

        Assert.Equal(("SPLIT-1", 1, "The stub's part: Settings page."), (settingsPage.Root!.Key, settingsPage.Part!.Place, settingsPage.Part.Covers));
        Assert.Equal(["Implement", "Review", "Review"], settingsPage.Runs.Select(r => r.Phase));
        Assert.Contains("## Its part of SPLIT-1", settingsPageBrief);
        Assert.Contains("- SPLIT-3, Theme switch", settingsPageBrief);
        Assert.Contains("## SPLIT-1's spec and approved plan", settingsPageRead);
        Assert.Contains("### Plan, ended `planned`", settingsPageRead);

        Assert.Equal("Blocked", withOneBlockerLeft.State);
        Assert.Empty(withOneBlockerLeft.Runs);
        Assert.Equal(["Implement", "Review", "Review"], fontSize.Runs.Select(r => r.Phase));
        Assert.Equal(["SPLIT-2", "SPLIT-3"], fontSize.Part!.BlockedBy);
        Assert.Equal("AwaitsChildren", rootWhileTheLastChildWaits.State);

        Assert.Equal("Done", done.State);
        Assert.All(done.Children!, c => Assert.Equal("Done", c.State));
        Assert.DoesNotContain(sofa.GitHub.RefChanges, c => c.Ref == "refs/heads/sofa/SPLIT-1" && c.Method is "PATCH" or "DELETE");
        Assert.DoesNotContain(sofa.GitHub.CommentsOn(Demo, issue), c => c.Body.StartsWith("### Implement · ", StringComparison.Ordinal));
        Assert.DoesNotContain(sofa.GitHub.CommentsOn(Demo, issue), c => c.Body.StartsWith("### Merged · SPLIT-2", StringComparison.Ordinal));
        Assert.Equal(["+sofa: triage", "-sofa: triage", "+sofa: spec", "-sofa: spec", "+sofa: plan", "-sofa: plan", "+sofa: integrate", "-sofa: integrate", "closed as completed"],
            sofa.GitHub.ChangesOf(Demo, issue));
    }

    [Fact]
    public async Task A_plan_whose_children_block_each_other_in_a_cycle_is_refused_at_finish_and_never_reaches_its_Gate_so()
    {
        const long issue = 310;
        var (kai, _) = await UserWithARunnerAsync(FakeGitHub.Kai, "Kai's key", runsAtOnce: 3);
        var project = await ProjectAsync("CYCLE", "sofa-cycle", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = "STUB: child Settings page after 2\nSTUB: child Theme switch after 1\nSTUB: correct the children",
        }, specGate: "Auto");
        sofa.GitHub.Write(Demo, issue, "Add a settings page", "With a theme switch.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a settings page", "sofa-cycle", FakeGitHub.Kai);
        var planned = await WorkItemUntilAsync(kai, project, "CYCLE-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var synthesis = planned.Runs.Single(r => r.Step == "Synthesis");
        var refused = (await _runs.WholeTranscriptAsync(kai, synthesis.RunId))
            .Single(e => e.Role == "System" && e.Text?.StartsWith("stub_finish_refused: ", StringComparison.Ordinal) == true).Text!;
        var plan = planned.PhaseEnds.Last(e => e.Phase == "Plan");

        Assert.Equal("stub_finish_refused: Children 1 and 2 block each other in a cycle: 1 is blocked by 2 and 2 by 1. No child can start before those blocking it are done, so take out a Block.", refused);
        Assert.Equal("Finished: planned", synthesis.EndedAs);
        Assert.Equal(synthesis.RunId, plan.RunId);
        Assert.Equal([[], []], plan.Children!.Select(c => c.BlockedBy ?? []));
    }

    [Fact]
    public async Task A_plan_of_one_child_runs_unsplit_through_Implement_and_Review_on_the_Work_Item_itself()
    {
        const long issue = 320;
        var (liv, _) = await UserWithARunnerAsync(FakeGitHub.Liv, "Liv's key", runsAtOnce: 3);
        var project = await ProjectAsync("UNSPLIT", "sofa-unsplit", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = "STUB: child Settings page",
        }, specGate: "Auto");
        sofa.GitHub.Write(Demo, issue, "Add a settings page", "Just the page.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a settings page", "sofa-unsplit", FakeGitHub.Liv);
        var planned = await WorkItemUntilAsync(liv, project, "UNSPLIT-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        await DecideAsync(liv, project, "UNSPLIT-1", "phases/Plan/approval", new { });
        var implemented = await WorkItemUntilAsync(liv, project, "UNSPLIT-1", w => w.State == "AwaitsPullRequest");
        var implementReport = await ReportOnAsync(issue, "Implement");

        Assert.Single(planned.PhaseEnds.Last(e => e.Phase == "Plan").Children!);
        Assert.Empty(implemented.Children!);
        Assert.Contains(implemented.Runs, r => r.Phase == "Implement");
        Assert.Contains(implemented.Runs, r => r.Phase == "Review");
        Assert.StartsWith("### Implement · UNSPLIT-1", implementReport.Body);
        Assert.DoesNotContain(sofa.GitHub.CommentsOn(Demo, issue), c => c.Body.StartsWith("### Split · ", StringComparison.Ordinal));
    }

    private async Task MergedIntoTheIntegrationBranchAsync(WebClientSignIn user, JsonElement project, long number, string key, string title, string rootKey)
    {
        await OpenedIntoTheIntegrationBranchAsync(user, project, number, key, title, rootKey);
        await sofa.GitHub.MergeAskedAsync(Demo, number, Cancellation);
        await MergedBySofaAsync(number, key, title, rootKey);
    }
}
