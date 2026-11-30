using System.Text.Json;
using Npgsql;

namespace Sofa.IntegrationTests;

public partial class FlowTests
{
    [Fact]
    public async Task Three_children_with_a_Block_merge_into_their_Integration_branch_one_at_a_time_in_order_and_the_roots_pull_request_opens()
    {
        const long issue = 330;
        var (mo, _) = await UserWithARunnerAsync(FakeGitHub.Mo, "Mo's key", runsAtOnce: 3);
        var project = await ProjectAsync("MERGE", "sofa-merge", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = ThreeChildren,
        }, specGate: "Auto");
        sofa.GitHub.Write(Demo, issue, "Add a settings page", "With a theme switch and a font-size choice.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a settings page", "sofa-merge", FakeGitHub.Mo);
        await WorkItemUntilAsync(mo, project, "MERGE-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        await DecideAsync(mo, project, "MERGE-1", "phases/Plan/approval", new { });
        var made = await EventuallyAsync(() => Task.FromResult(
            sofa.GitHub.RefChanges.SingleOrDefault(c => c is { Ref: "refs/heads/sofa/MERGE-1", Method: "POST" })));
        await GitHubWebhooks.PushedAsync(sofa, Demo, "refs/heads/sofa/MERGE-1", NoCommit, FakeGitHub.MainHead, FakeGitHub.AppBot, created: true);
        var split = await WorkItemUntilAsync(mo, project, "MERGE-1",
            w => w.Children is [{ State: "AwaitsPullRequest" }, { State: "AwaitsPullRequest" }, { State: "Blocked" }]);
        var settingsPage = await WorkItemUntilAsync(mo, project, "MERGE-2", w => w.State == "AwaitsPullRequest");
        var settingsPageBrief = await BriefOfAsync(mo, settingsPage.Runs.First(r => r.Phase == "Implement").RunId);

        await OpenedIntoTheIntegrationBranchAsync(mo, project, 400, "MERGE-2", "Settings page", "MERGE-1");
        await sofa.GitHub.MergeAskedAsync(Demo, 400, Cancellation);
        await OpenedIntoTheIntegrationBranchAsync(mo, project, 401, "MERGE-3", "Theme switch", "MERGE-1");
        var queuedBehind = await WorkItemUntilAsync(mo, project, "MERGE-3", w => w.State == "QueuedToMerge");
        await Task.Delay(TimeSpan.FromSeconds(4), Cancellation);
        var askedWhileTheFirstMerges = sofa.GitHub.MergesAsked.Where(m => m.Repository == Demo && m.Number is >= 400 and <= 402).Select(m => m.Number).ToList();

        await MergedBySofaAsync(400, "MERGE-2", "Settings page", "MERGE-1");
        await WorkItemUntilAsync(mo, project, "MERGE-2", w => w.State == "Done");
        await sofa.GitHub.MergeAskedAsync(Demo, 401, Cancellation);
        await MergedBySofaAsync(401, "MERGE-3", "Theme switch", "MERGE-1");
        var fontSize = await WorkItemUntilAsync(mo, project, "MERGE-4", w => w.State == "AwaitsPullRequest");
        var fontSizeBrief = await BriefOfAsync(mo, fontSize.Runs.First(r => r.Phase == "Implement").RunId);
        await OpenedIntoTheIntegrationBranchAsync(mo, project, 402, "MERGE-4", "Font size", "MERGE-1");
        await sofa.GitHub.MergeAskedAsync(Demo, 402, Cancellation);
        await MergedBySofaAsync(402, "MERGE-4", "Font size", "MERGE-1");

        var rootPullRequest = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.PullRequestsOpenedBySofa
            .SingleOrDefault(p => p.HeadBranch == "sofa/MERGE-1")));
        var awaitingItsMerge = await WorkItemUntilAsync(mo, project, "MERGE-1", w => w is { State: "AwaitsPullRequest", PullRequest: not null });
        var integratedReport = await ReportOnAsync(issue, "Integrated");
        var codesOwnPushesLeft = await EventuallyAsync(async () => await PushesByCodeLeftAsync("refs/heads/sofa/MERGE-1") is 0 ? 0L : (long?)null);

        await GitHubWebhooks.PullRequestAsync(sofa, Demo, rootPullRequest.Number, "closed", rootPullRequest.Title, "sofa/MERGE-1", merged: true);
        var done = await WorkItemUntilAsync(mo, project, "MERGE-1", w => w.State == "Done");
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

    private const string NoCommit = "0000000000000000000000000000000000000000";

    private async Task OpenedIntoTheIntegrationBranchAsync(WebClientSignIn user, JsonElement project, long number, string key, string title, string rootKey)
    {
        sofa.GitHub.PullRequests[(Demo, number)] = new PullRequestOnFake($"{key}: {title}", $"sofa/{key}", false, false, $"sofa/{rootKey}",
            HeadSha: FakeGitHub.HeadOf(number));
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, number, "opened", $"{key}: {title}", $"sofa/{key}", baseBranch: $"sofa/{rootKey}",
            headSha: FakeGitHub.HeadOf(number));
        await WorkItemUntilAsync(user, project, key, w => w.PullRequest?.State == "Open");
    }

    private async Task MergedBySofaAsync(long number, string key, string title, string rootKey)
    {
        var before = sofa.GitHub.HeadOfBranch(Demo, $"sofa/{rootKey}");
        var mergeCommit = sofa.GitHub.Merge(Demo, number);
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, number, "closed", $"{key}: {title}", $"sofa/{key}", merged: true,
            baseBranch: $"sofa/{rootKey}", headSha: FakeGitHub.HeadOf(number), mergeCommitSha: mergeCommit);
        await GitHubWebhooks.PushedAsync(sofa, Demo, $"refs/heads/sofa/{rootKey}", before, mergeCommit, FakeGitHub.AppBot);
    }

    private async Task<long> PushesByCodeLeftAsync(string gitRef)
    {
        await using var database = new NpgsqlConnection(await sofa.App.GetConnectionStringAsync("sofa", Cancellation));
        await database.OpenAsync(Cancellation);
        await using var query = new NpgsqlCommand("select count(*) from code.pushes_by_code where ref = @ref", database);
        query.Parameters.AddWithValue("ref", gitRef);
        return (long)(await query.ExecuteScalarAsync(Cancellation))!;
    }
}
