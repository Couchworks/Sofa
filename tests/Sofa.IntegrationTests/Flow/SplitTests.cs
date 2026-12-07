using System.Net;
using System.Text.Json;
using Sofa.Contracts;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class SplitTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;
    private const string ThreeChildren = "STUB: child Settings page\nSTUB: child Theme switch\nSTUB: child Font size after 1, 2";

    private readonly TestRuns _runs = new(sofa);
    private readonly TestFlows _flows = new(sofa);
    private readonly TestIntegrationBranches _branches = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_approved_plan_makes_its_children_and_their_Blocks_which_are_built_and_reviewed_on_their_own_and_a_blocked_one_starts_once_those_blocking_it_are_merged()
    {
        const long issue = 300;
        var (jun, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Jun, "Jun's key", runsAtOnce: 3);
        var project = await ProjectSplittingIntoThreeAsync("SPLIT", "sofa-split", issue);

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a settings page", "sofa-split", FakeGitHub.Jun);
        var planned = await _flows.WorkItemUntilAsync(jun, project, "SPLIT-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var plan = planned.PhaseEnds.Last(e => e.Phase == "Plan");

        var approving = await _flows.DecideAsync(jun, project, "SPLIT-1", "phases/Plan/approval", new { });
        var split = await _flows.WorkItemUntilAsync(jun, project, "SPLIT-1",
            w => w.State == "AwaitsChildren" && w.Children is [{ State: "AwaitsPullRequest" }, { State: "AwaitsPullRequest" }, { State: "Blocked" }]);
        var splitReport = await _flows.ReportOnAsync(issue, "Split");
        var settingsPage = await _flows.WorkItemUntilAsync(jun, project, "SPLIT-2", w => w.State == "AwaitsPullRequest");
        var settingsPageBrief = await _flows.BriefOfAsync(jun, settingsPage.Runs.Single(r => r.Phase == "Implement").RunId);
        var settingsPageRead = WorkItemReadIn(await _runs.WholeTranscriptAsync(jun, settingsPage.Runs.Single(r => r.Phase == "Implement").RunId));

        await _branches.MergedIntoTheIntegrationBranchAsync(jun, project, issue + 1, "SPLIT-2", "Settings page", "SPLIT-1");
        await _flows.WorkItemUntilAsync(jun, project, "SPLIT-2", w => w.State == "Done");
        var withOneBlockerLeft = await _flows.WorkItemUntilAsync(jun, project, "SPLIT-4", w => w.State == "Blocked");
        await _branches.MergedIntoTheIntegrationBranchAsync(jun, project, issue + 2, "SPLIT-3", "Theme switch", "SPLIT-1");
        var fontSize = await _flows.WorkItemUntilAsync(jun, project, "SPLIT-4", w => w.State == "AwaitsPullRequest");
        var rootWhileTheLastChildWaits = await _flows.WorkItemUntilAsync(jun, project, "SPLIT-1", w => w.Children![2].State == "AwaitsPullRequest");
        await _branches.MergedIntoTheIntegrationBranchAsync(jun, project, issue + 3, "SPLIT-4", "Font size", "SPLIT-1");
        var rootPullRequest = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.PullRequestsOpenedBySofa
            .SingleOrDefault(p => p.HeadBranch == "sofa/SPLIT-1")));
        await _flows.WorkItemUntilAsync(jun, project, "SPLIT-1", w => w is { State: "AwaitsValidation", PullRequest: not null });
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, rootPullRequest.Number, "closed", rootPullRequest.Title, "sofa/SPLIT-1", merged: true);
        var done = await _flows.WorkItemUntilAsync(jun, project, "SPLIT-1", w => w.State == "Done");
        await EventuallyAsync(() => Task.FromResult(sofa.GitHub.ChangesOf(Demo, issue).Contains("closed as completed") ? true : (bool?)null));
        var children = await Task.WhenAll(new[] { "SPLIT-2", "SPLIT-3", "SPLIT-4" }.Select(key => _flows.WorkItemUntilAsync(jun, project, key, _ => true)));
        var rootFigures = await _flows.FiguresAsync(jun, project, "SPLIT-1");
        var settingsPageFigures = await _flows.FiguresAsync(jun, project, "SPLIT-2");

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
        var runsOfTheRootAndItsChildren = done.Runs.Count + children.Sum(c => c.Runs.Count);
        Assert.Equal((runsOfTheRootAndItsChildren, 0), (rootFigures.Runs, rootFigures.RunsWithoutFigures));
        Assert.Equal((StubWorker.CostOfARun * runsOfTheRootAndItsChildren, 3 * runsOfTheRootAndItsChildren, false),
            (rootFigures.Total!.Cost, rootFigures.Total.Turns, rootFigures.Total.AtApiPrices));
        Assert.Equal(children[0].Runs.Count, settingsPageFigures.Runs);
        Assert.DoesNotContain(sofa.GitHub.RefChanges, c => c.Ref == "refs/heads/sofa/SPLIT-1" && c.Method is "PATCH" or "DELETE");
        Assert.DoesNotContain(sofa.GitHub.CommentsOn(Demo, issue), c => c.Body.StartsWith("### Implement · ", StringComparison.Ordinal));
        Assert.DoesNotContain(sofa.GitHub.CommentsOn(Demo, issue), c => c.Body.StartsWith("### Merged · SPLIT-2", StringComparison.Ordinal));
        Assert.Equal(["+sofa: triage", "-sofa: triage", "+sofa: spec", "-sofa: spec", "+sofa: plan", "-sofa: plan", "+sofa: integrate", "-sofa: integrate", "+sofa: validate",
                "-sofa: validate", "closed as completed"],
            sofa.GitHub.ChangesOf(Demo, issue));
    }

    [Fact]
    public async Task A_plan_whose_children_block_each_other_in_a_cycle_is_refused_at_finish_and_never_reaches_its_Gate_so()
    {
        const long issue = 310;
        var (kai, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Kai, "Kai's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("CYCLE", "sofa-cycle", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = "STUB: child Settings page after 2\nSTUB: child Theme switch after 1\nSTUB: correct the children",
        }, specGate: "Auto");
        sofa.GitHub.Write(Demo, issue, "Add a settings page", "With a theme switch.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a settings page", "sofa-cycle", FakeGitHub.Kai);
        var planned = await _flows.WorkItemUntilAsync(kai, project, "CYCLE-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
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
        var (liv, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Liv, "Liv's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("UNSPLIT", "sofa-unsplit", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = "STUB: child Settings page",
        }, specGate: "Auto");
        sofa.GitHub.Write(Demo, issue, "Add a settings page", "Just the page.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a settings page", "sofa-unsplit", FakeGitHub.Liv);
        var planned = await _flows.WorkItemUntilAsync(liv, project, "UNSPLIT-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        await _flows.DecideAsync(liv, project, "UNSPLIT-1", "phases/Plan/approval", new { });
        var implemented = await _flows.WorkItemUntilAsync(liv, project, "UNSPLIT-1", w => w.State == "AwaitsPullRequest");
        var implementReport = await _flows.ReportOnAsync(issue, "Implement");

        Assert.Single(planned.PhaseEnds.Last(e => e.Phase == "Plan").Children!);
        Assert.Empty(implemented.Children!);
        Assert.Contains(implemented.Runs, r => r.Phase == "Implement");
        Assert.Contains(implemented.Runs, r => r.Phase == "Review");
        Assert.StartsWith("### Implement · UNSPLIT-1", implementReport.Body);
        Assert.DoesNotContain(sofa.GitHub.CommentsOn(Demo, issue), c => c.Body.StartsWith("### Split · ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Three_children_with_a_Block_merge_into_their_Integration_branch_one_at_a_time_in_order_and_the_roots_pull_request_opens()
    {
        const long issue = 330;
        var (mo, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Mo, "Mo's key", runsAtOnce: 3);
        var project = await ProjectSplittingIntoThreeAsync("MERGE", "sofa-merge", issue);

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a settings page", "sofa-merge", FakeGitHub.Mo);
        await _flows.WorkItemUntilAsync(mo, project, "MERGE-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        await _flows.DecideAsync(mo, project, "MERGE-1", "phases/Plan/approval", new { });
        var made = await EventuallyAsync(() => Task.FromResult(
            sofa.GitHub.RefChanges.SingleOrDefault(c => c is { Ref: "refs/heads/sofa/MERGE-1", Method: "POST" })));
        await GitHubWebhooks.PushedAsync(sofa, Demo, "refs/heads/sofa/MERGE-1", TestIntegrationBranches.NoCommit, FakeGitHub.MainHead, FakeGitHub.AppBot, created: true);
        var split = await _flows.WorkItemUntilAsync(mo, project, "MERGE-1",
            w => w.Children is [{ State: "AwaitsPullRequest" }, { State: "AwaitsPullRequest" }, { State: "Blocked" }]);
        var settingsPage = await _flows.WorkItemUntilAsync(mo, project, "MERGE-2", w => w.State == "AwaitsPullRequest");
        var settingsPageBrief = await _flows.BriefOfAsync(mo, settingsPage.Runs.First(r => r.Phase == "Implement").RunId);

        await _branches.OpenedIntoTheIntegrationBranchAsync(mo, project, 400, "MERGE-2", "Settings page", "MERGE-1");
        await sofa.GitHub.MergeAskedAsync(Demo, 400);
        await _branches.OpenedIntoTheIntegrationBranchAsync(mo, project, 401, "MERGE-3", "Theme switch", "MERGE-1");
        var queuedBehind = await _flows.WorkItemUntilAsync(mo, project, "MERGE-3", w => w.State == "QueuedToMerge");
        await ServiceLogs.LoggedAsync(sofa, SofaServices.Code,
            line => line.Contains("Code merges nothing next into sofa/MERGE-1 of acme/demo: 1 merging, 1 waiting", StringComparison.Ordinal));
        var askedWhileTheFirstMerges = sofa.GitHub.MergesAsked.Where(m => m.Repository == Demo && m.Number is >= 400 and <= 402).Select(m => m.Number).ToList();

        await _branches.MergedBySofaAsync(400, "MERGE-2", "Settings page", "MERGE-1");
        await _flows.WorkItemUntilAsync(mo, project, "MERGE-2", w => w.State == "Done");
        await sofa.GitHub.MergeAskedAsync(Demo, 401);
        await _branches.MergedBySofaAsync(401, "MERGE-3", "Theme switch", "MERGE-1");
        var fontSize = await _flows.WorkItemUntilAsync(mo, project, "MERGE-4", w => w.State == "AwaitsPullRequest");
        var fontSizeBrief = await _flows.BriefOfAsync(mo, fontSize.Runs.First(r => r.Phase == "Implement").RunId);
        await _branches.OpenedIntoTheIntegrationBranchAsync(mo, project, 402, "MERGE-4", "Font size", "MERGE-1");
        await sofa.GitHub.MergeAskedAsync(Demo, 402);
        await _branches.MergedBySofaAsync(402, "MERGE-4", "Font size", "MERGE-1");

        var rootPullRequest = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.PullRequestsOpenedBySofa
            .SingleOrDefault(p => p.HeadBranch == "sofa/MERGE-1")));
        var awaitingItsMerge = await _flows.WorkItemUntilAsync(mo, project, "MERGE-1", w => w is { State: "AwaitsValidation", PullRequest: not null });
        var integratedReport = await _flows.ReportOnAsync(issue, "Integrated");
        var codesOwnPushesLeft = await EventuallyAsync(async () => await PushesByCodeLeftAsync("refs/heads/sofa/MERGE-1") is 0 ? 0L : (long?)null);

        await GitHubWebhooks.PullRequestAsync(sofa, Demo, rootPullRequest.Number, "closed", rootPullRequest.Title, "sofa/MERGE-1", merged: true);
        var done = await _flows.WorkItemUntilAsync(mo, project, "MERGE-1", w => w.State == "Done");
        await EventuallyAsync(() => Task.FromResult(sofa.GitHub.ChangesOf(Demo, issue).Contains("closed as completed") ? true : (bool?)null));

        Assert.Equal($$"""{"ref":"refs/heads/sofa/MERGE-1","sha":"{{FakeGitHub.MainHead}}"}""", made.Body);
        Assert.Equal("sofa/MERGE-1", split.IntegrationBranch);
        Assert.Contains("`gh pr create --base sofa/MERGE-1 --title … --body …`", settingsPageBrief);
        Assert.Contains("`gh pr create --base sofa/MERGE-1 --title … --body …`", fontSizeBrief);

        Assert.Equal([400], askedWhileTheFirstMerges);
        Assert.Equal("QueuedToMerge", queuedBehind.State);
        Assert.Equal([400, 401, 402], sofa.GitHub.MergesAsked.Where(m => m.Repository == Demo && m.Number is >= 400 and <= 402).Select(m => m.Number));
        Assert.All(sofa.GitHub.MergesAsked.Where(m => m.Number is >= 400 and <= 402), m => Assert.Equal(FakeGitHub.HeadOf(m.Number), m.Sha));

        Assert.Equal(("main", "MERGE-1: Add a settings page"), (rootPullRequest.BaseBranch, rootPullRequest.Title));
        Assert.Equal(rootPullRequest.Url, awaitingItsMerge.PullRequest!.Url);
        Assert.All(awaitingItsMerge.Children!, c => Assert.Equal("Done", c.State));
        Assert.Contains("Every child of MERGE-1 is merged into its Integration branch, sofa/MERGE-1: MERGE-2, MERGE-3 and MERGE-4.", integratedReport.Body);
        Assert.Contains(rootPullRequest.Url, integratedReport.Body);

        Assert.Equal(0, codesOwnPushesLeft);
        Assert.DoesNotContain(sofa.GitHub.RefChanges, c => c.Ref == "refs/heads/sofa/MERGE-1" && c.Method is "PATCH" or "DELETE");
        Assert.All(awaitingItsMerge.Children!, c => Assert.Null(c.Waiting));

        Assert.Equal("Done", done.State);
        Assert.Single(sofa.GitHub.CommentsOn(Demo, issue), c => c.Body.StartsWith("### Merged · MERGE-1", StringComparison.Ordinal));
    }

    private Task<long> PushesByCodeLeftAsync(string gitRef) =>
        sofa.Database.ScalarAsync<long>("select count(*) from code.pushes_by_code where ref = @ref", ("ref", gitRef));

    private async Task<JsonElement> ProjectSplittingIntoThreeAsync(string key, string label, long issue)
    {
        var project = await _flows.ProjectAsync(key, label, new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = ThreeChildren,
        }, specGate: "Auto");
        sofa.GitHub.Write(Demo, issue, "Add a settings page", "With a theme switch and a font-size choice.");
        return project;
    }
}
