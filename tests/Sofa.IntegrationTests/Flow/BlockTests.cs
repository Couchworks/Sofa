using System.Text.Json;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class BlockTests(SofaApp sofa)
{
    private const string Blocks = "acme/blocks";
    private const string AsksAtPlan = "STUB: ask once Which page should it go on?";

    private readonly TestFlows _flows = new(sofa, Blocks);
    private readonly TestIntegrationBranches _branches = new(sofa, Blocks);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Block_between_two_Requests_is_listed_on_both_roots_pages_a_Block_closing_a_cycle_is_refused_and_a_User_removes_one()
    {
        var (zed, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Zed, "Zed's key");
        var project = await _flows.ProjectAsync("BLKC", "sofa-blkc", new() { ["Triage"] = "STUB: outcome small", ["Plan"] = AsksAtPlan });
        await LabelledAsync(zed, project, 2001, "Add a theme switch", "sofa-blkc", FakeGitHub.Zed, "BLKC-1");
        await LabelledAsync(zed, project, 2002, "Remember the theme", "sofa-blkc", FakeGitHub.Zed, "BLKC-2");

        using var added = await _flows.DecideAsync(zed, project, "BLKC-2", "blocks", new { blockedBy = "BLKC-1" });
        var blocking = await _flows.WorkItemUntilAsync(zed, project, "BLKC-1", w => w.Blocks?.Blocking.Count == 1);
        using var closingACycle = await _flows.DecideAsync(zed, project, "BLKC-1", "blocks", new { blockedBy = "BLKC-2" });
        using var removed = await _flows.UndoAsync(zed, project, "BLKC-2", "blocks/BLKC-1");
        var unblocked = await _flows.WorkItemUntilAsync(zed, project, "BLKC-2", w => w.Blocks?.BlockedBy.Count == 0);

        Assert.True(added.IsSuccessStatusCode, await added.Content.ReadAsStringAsync(Cancellation));
        Assert.Equal(["BLKC-1"], (await added.Content.ReadFromJsonAsync<WorkItem>(Cancellation))!.Blocks!.BlockedBy.Select(b => b.Key));
        Assert.Equal(new Block("BLKC-2", "Remember the theme", "AwaitsAnswer", "Plan", false), Assert.Single(blocking.Blocks!.Blocking));
        Assert.Equal(400, (int)closingACycle.StatusCode);
        Assert.Contains("BLKC-1 can't be blocked by BLKC-2: BLKC-2 is already blocked by BLKC-1, so the Block would close a cycle.",
            await closingACycle.Content.ReadAsStringAsync(Cancellation));
        Assert.True(removed.IsSuccessStatusCode, await removed.Content.ReadAsStringAsync(Cancellation));
        Assert.Empty(unblocked.Blocks!.Blocking);
    }

    [Fact]
    public async Task A_blocked_Request_waits_to_start_from_its_blockers_Integration_branch_and_a_moved_blocking_branch_is_merged_into_it_by_the_Integrator()
    {
        const long blockerPullRequest = 2111;
        const long blockedPullRequest = 2112;
        var blockerHead = new string('1', 39) + "a";
        var blockerMovedHead = new string('1', 39) + "b";
        var blockedHead = new string('2', 39) + "a";
        var integratedHead = new string('2', 39) + "b";
        var (yul, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Yul, "Yul's key");
        var project = await _flows.ProjectAsync("BLKM", "sofa-blkm", new()
        {
            ["Triage"] = "STUB: outcome small",
            ["Plan"] = AsksAtPlan,
            ["Integrate"] = TestIntegrationBranches.IntegratorTakesAWhile,
        });
        await LabelledAsync(yul, project, 2011, "Add a theme switch", "sofa-blkm", FakeGitHub.Yul, "BLKM-1");
        await LabelledAsync(yul, project, 2012, "Remember the theme", "sofa-blkm", FakeGitHub.Yul, "BLKM-2");
        using var added = await _flows.DecideAsync(yul, project, "BLKM-2", "blocks", new { blockedBy = "BLKM-1" });

        await AnsweredAsync(yul, project, "BLKM-2");
        var waiting = await _flows.WorkItemUntilAsync(yul, project, "BLKM-2", w => w is { State: "Blocked", Phase: "Plan" });
        await AnsweredAsync(yul, project, "BLKM-1");
        sofa.GitHub.PushBranch(Blocks, "sofa/BLKM-1", blockerHead);
        await PullRequestOpenedAsync(yul, project, "BLKM-1", blockerPullRequest, blockerHead);
        await _flows.WorkItemUntilAsync(yul, project, "BLKM-1", w => w is { State: "AwaitsValidation", Phase: "Validate" });
        var merged = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.BranchMerges.SingleOrDefault(m => m.Into == "sofa/BLKM-2")));
        var made = sofa.GitHub.RefChanges.Single(c => c is { Method: "POST", Ref: "refs/heads/sofa/BLKM-2" });
        await GitHubWebhooks.PushedAsync(sofa, Blocks, "refs/heads/sofa/BLKM-2", TestIntegrationBranches.NoCommit, FakeGitHub.MainHead, FakeGitHub.AppBot,
            created: true);
        await GitHubWebhooks.PushedAsync(sofa, Blocks, "refs/heads/sofa/BLKM-2", FakeGitHub.MainHead, merged.Commit!, FakeGitHub.AppBot);
        var implementing = await _flows.WorkItemUntilAsync(yul, project, "BLKM-2", w => w.Phase is "Implement" or "Review");
        var buildersBrief = await _flows.BriefOfAsync(yul, implementing.Runs.First(r => r.Phase == "Implement").RunId);
        await PullRequestOpenedAsync(yul, project, "BLKM-2", blockedPullRequest, blockedHead);
        await _flows.WorkItemUntilAsync(yul, project, "BLKM-2", w => w is { State: "AwaitsValidation", Phase: "Validate" });

        await HeadMovedAsync(blockerPullRequest, "BLKM-1", blockerMovedHead);
        var integrating = await _flows.WorkItemUntilAsync(yul, project, "BLKM-2", w => w is { Phase: "Integrate", State: "Running" });
        var integratorRun = integrating.Runs.Single(r => r.Phase == "Integrate").RunId;
        var grant = await _branches.GrantOfAsync(integratorRun);
        var integratorsBrief = await _flows.BriefOfAsync(yul, integratorRun);
        await GitHubWebhooks.PushedAsync(sofa, Blocks, "refs/heads/sofa/BLKM-2", merged.Commit!, integratedHead, FakeGitHub.AppBot);
        await HeadMovedAsync(blockedPullRequest, "BLKM-2", integratedHead);
        var validatedAgain = await _flows.WorkItemUntilAsync(yul, project, "BLKM-2",
            w => w is { State: "AwaitsValidation", Validation.Head: var head } && head == integratedHead && w.Runs.Single(r => r.Phase == "Integrate").EndedAs is not null);

        Assert.True(added.IsSuccessStatusCode, await added.Content.ReadAsStringAsync(Cancellation));
        Assert.Equal("BLKM-1", Assert.Single(waiting.Blocks!.BlockedBy).Key);
        Assert.DoesNotContain(waiting.Runs, r => r.Phase == "Implement");
        Assert.Contains(FakeGitHub.MainHead, made.Body);
        Assert.Equal(("sofa/BLKM-2", "sofa/BLKM-1"), (merged.Into, merged.Branch));
        Assert.Contains("BLKM-2 is Blocked by BLKM-1: its branch, sofa/BLKM-2, started from sofa/BLKM-1", buildersBrief);
        Assert.Equal(("sofa/BLKM-2", 0), (grant.OwnBranch, grant.AlsoPushes.Count));
        Assert.Contains("## The work to merge in", integratorsBrief);
        Assert.Contains("`git merge origin/sofa/BLKM-1`", integratorsBrief);
        Assert.Equal("Finished: integrated", validatedAgain.Runs.Single(r => r.Phase == "Integrate").EndedAs);
        Assert.DoesNotContain(sofa.GitHub.RefChanges, c => c.Ref == "refs/heads/sofa/BLKM-2" && c.Method is "PATCH" or "DELETE");
    }

    private async Task LabelledAsync(WebClientSignIn user, JsonElement project, long issue, string title, string label, GitHubAccountOnFake by, string key)
    {
        sofa.GitHub.Write(Blocks, issue, title, $"{title}, please.");
        await GitHubWebhooks.LabeledAsync(sofa, Blocks, issue, title, label, by);
        await _flows.WorkItemUntilAsync(user, project, key, w => w is { State: "AwaitsAnswer", Phase: "Plan" });
    }

    private async Task AnsweredAsync(WebClientSignIn user, JsonElement project, string key)
    {
        var asking = await _flows.WorkItemUntilAsync(user, project, key, w => w.Questions.Any(q => q.Answer is null));
        using var answered = await _flows.DecideAsync(user, project, key, $"questions/{asking.Questions.First(q => q.Answer is null).Id}/answer",
            new { answer = "On the settings page." });
        Assert.True(answered.IsSuccessStatusCode, await answered.Content.ReadAsStringAsync(Cancellation));
    }

    private async Task PullRequestOpenedAsync(WebClientSignIn user, JsonElement project, string key, long number, string head)
    {
        await _flows.WorkItemUntilAsync(user, project, key, w => w.Phase is "Implement" or "Review");
        sofa.GitHub.PullRequests[(Blocks, number)] = new PullRequestOnFake($"{key}: change", $"sofa/{key}", false, false, "main",
            HeadSha: head, Number: number, Url: $"https://github.com/{Blocks}/pull/{number}", Body: "Changes it.");
        await GitHubWebhooks.PullRequestAsync(sofa, Blocks, number, "opened", $"{key}: change", $"sofa/{key}", headSha: head);
    }

    private async Task HeadMovedAsync(long number, string key, string head)
    {
        sofa.GitHub.PullRequests[(Blocks, number)] = sofa.GitHub.PullRequests[(Blocks, number)] with { HeadSha = head };
        await GitHubWebhooks.PullRequestAsync(sofa, Blocks, number, "synchronize", $"{key}: change", $"sofa/{key}", headSha: head);
    }
}
