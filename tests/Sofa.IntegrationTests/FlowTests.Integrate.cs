using System.Text.Json;
using Npgsql;

namespace Sofa.IntegrationTests;

public partial class FlowTests
{
    private const string TwoChildren = "STUB: child Settings page\nSTUB: child Theme switch";
    private const string IntegratorTakesAWhile = "STUB: take 15s";

    [Fact]
    public async Task A_child_left_conflicting_by_its_siblings_merge_is_resolved_by_the_Integrator_and_merged_without_a_new_Review_or_a_User()
    {
        const long issue = 340;
        var resolvedHead = new string('c', 40);
        var (ana, _) = await UserWithARunnerAsync(FakeGitHub.Ana, "Ana's key", runsAtOnce: 3);
        var project = await ProjectAsync("INTEG", "sofa-integ", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = TwoChildren,
            ["Integrate"] = IntegratorTakesAWhile,
        }, specGate: "Auto");
        await SplitAsync(ana, project, issue, "INTEG", "sofa-integ", FakeGitHub.Ana);
        await WorkItemUntilAsync(ana, project, "INTEG-2", w => w.State == "AwaitsPullRequest");
        await WorkItemUntilAsync(ana, project, "INTEG-3", w => w.State == "AwaitsPullRequest");

        await OpenedIntoTheIntegrationBranchAsync(ana, project, 410, "INTEG-2", "Settings page", "INTEG-1");
        await sofa.GitHub.MergeAskedAsync(Demo, 410, Cancellation);
        await OpenedIntoTheIntegrationBranchAsync(ana, project, 411, "INTEG-3", "Theme switch", "INTEG-1");
        await WorkItemUntilAsync(ana, project, "INTEG-3", w => w.State == "QueuedToMerge");
        sofa.GitHub.PullRequests[(Demo, 411)] = sofa.GitHub.PullRequests[(Demo, 411)] with { Mergeable = false };
        await MergedBySofaAsync(410, "INTEG-2", "Settings page", "INTEG-1");

        var integrating = await WorkItemUntilAsync(ana, project, "INTEG-3", w => w is { Phase: "Integrate", State: "Running" });
        var integratorRun = integrating.Runs.Single(r => r.Phase == "Integrate");
        var grant = await GrantOfAsync(integratorRun.RunId);
        var integratorBrief = await BriefOfAsync(ana, integratorRun.RunId);
        await GitHubWebhooks.PushedAsync(sofa, Demo, "refs/heads/sofa/INTEG-3", FakeGitHub.HeadOf(411), resolvedHead, FakeGitHub.AppBot);
        sofa.GitHub.PullRequests[(Demo, 411)] = sofa.GitHub.PullRequests[(Demo, 411)] with { Mergeable = true, HeadSha = resolvedHead };
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 411, "synchronize", "INTEG-3: Theme switch", "sofa/INTEG-3", baseBranch: "sofa/INTEG-1",
            headSha: resolvedHead);
        var queuedAgain = await WorkItemUntilAsync(ana, project, "INTEG-3",
            w => w.State == "QueuedToMerge" && w.Runs.Single(r => r.Phase == "Integrate").EndedAs is not null);
        var mergeAtTheResolvedHead = await EventuallyAsync(() => Task.FromResult(
            sofa.GitHub.MergesAsked.FirstOrDefault(m => m is { Repository: Demo, Number: 411 } && m.Sha == resolvedHead)));
        await MergedBySofaAsync(411, "INTEG-3", "Theme switch", "INTEG-1");
        var done = await WorkItemUntilAsync(ana, project, "INTEG-3", w => w.State == "Done");

        var root = await WorkItemUntilAsync(ana, project, "INTEG-1", w => w is { State: "AwaitsPullRequest", PullRequest: not null });
        var inbox = await InboxAsync(ana);

        Assert.Equal("sofa/INTEG-3", grant.OwnBranch);
        Assert.Equal(["sofa/INTEG-1", "sofa/INTEG-2"], grant.AlsoPushes);
        Assert.Contains("## The conflict to resolve", integratorBrief);
        Assert.Contains("https://github.com/acme/demo/pull/411 no longer merges into its Integration branch, sofa/INTEG-1", integratorBrief);
        Assert.Contains("`git merge origin/sofa/INTEG-1`", integratorBrief);
        Assert.Equal("Finished: integrated", queuedAgain.Runs.Single(r => r.Phase == "Integrate").EndedAs);
        Assert.Equal(resolvedHead, mergeAtTheResolvedHead.Sha);
        Assert.Equal(["Implement", "Review", "Review", "Integrate"], done.Runs.Select(r => r.Phase));
        Assert.DoesNotContain(sofa.GitHub.RefChanges, c => c.Ref == "refs/heads/sofa/INTEG-3");
        Assert.DoesNotContain(inbox, i => i.WorkItemKey is "INTEG-1" or "INTEG-2" or "INTEG-3");
        Assert.Equal("Integrate", root.Phase);
        Assert.DoesNotContain(root.Runs, r => r.Phase == "Integrate");
    }

    [Fact]
    public async Task A_roots_pull_request_left_conflicting_by_the_main_branch_is_resolved_by_the_Integrator_pushing_the_Integration_branch_without_a_User()
    {
        const long issue = 350;
        var resolvedHead = new string('d', 40);
        var (ben, _) = await UserWithARunnerAsync(FakeGitHub.Ben, "Ben's key", runsAtOnce: 3);
        var (project, rootPullRequest) = await RootAwaitingItsMergeAsync(ben, issue, "ROOTC", "sofa-rootc", FakeGitHub.Ben, 420);

        var integratorRun = await RootsIntegratorStartedAsync(ben, project, rootPullRequest, "ROOTC-1");
        var grant = await GrantOfAsync(integratorRun);
        var integratorBrief = await BriefOfAsync(ben, integratorRun);
        await GitHubWebhooks.PushedAsync(sofa, Demo, "refs/heads/sofa/ROOTC-1", sofa.GitHub.HeadOfBranch(Demo, "sofa/ROOTC-1"), resolvedHead,
            FakeGitHub.AppBot);
        await GitHubWebhooks.PushedAsync(sofa, Demo, "refs/heads/sofa/ROOTC-2", FakeGitHub.HeadOf(420), new string('f', 40), FakeGitHub.AppBot);
        sofa.GitHub.PullRequests[(Demo, rootPullRequest.Number)] = sofa.GitHub.PullRequests[(Demo, rootPullRequest.Number)] with
        {
            Mergeable = true,
            HeadSha = resolvedHead,
        };
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, rootPullRequest.Number, "synchronize", rootPullRequest.Title, "sofa/ROOTC-1",
            headSha: resolvedHead);
        var awaitingItsMergeAgain = await WorkItemUntilAsync(ben, project, "ROOTC-1",
            w => w.State == "AwaitsPullRequest" && w.Runs.Single(r => r.Phase == "Integrate").EndedAs is not null);
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, rootPullRequest.Number, "closed", rootPullRequest.Title, "sofa/ROOTC-1", merged: true);
        var done = await WorkItemUntilAsync(ben, project, "ROOTC-1", w => w.State == "Done");
        var inbox = await InboxAsync(ben);

        Assert.Equal("sofa/ROOTC-1", grant.OwnBranch);
        Assert.Equal(["sofa/ROOTC-2", "sofa/ROOTC-3"], grant.AlsoPushes);
        Assert.Contains($"{rootPullRequest.Url} no longer merges into the main branch", integratorBrief);
        Assert.Contains("Your own branch is the Integration branch, sofa/ROOTC-1", integratorBrief);
        Assert.Contains("`git merge origin/HEAD`", integratorBrief);
        Assert.Equal("Finished: integrated", awaitingItsMergeAgain.Runs.Single(r => r.Phase == "Integrate").EndedAs);
        Assert.Equal(("Integrate", null), (awaitingItsMergeAgain.Phase, awaitingItsMergeAgain.Waiting));
        Assert.DoesNotContain(sofa.GitHub.RefChanges, c => c.Ref is "refs/heads/sofa/ROOTC-1" && c.Method is "PATCH" or "DELETE");
        Assert.DoesNotContain(sofa.GitHub.RefChanges, c => c.Ref is "refs/heads/sofa/ROOTC-2");
        Assert.DoesNotContain(inbox, i => i.WorkItemKey == "ROOTC-1");
        Assert.Equal("Done", done.State);
    }

    [Fact]
    public async Task An_Integrators_push_outside_its_Integration_branch_and_its_Requests_children_is_undone_and_ends_it_waiting_for_a_User()
    {
        const long issue = 360;
        var (cal, _) = await UserWithARunnerAsync(FakeGitHub.Cal, "Cal's key", runsAtOnce: 3);
        var (project, rootPullRequest) = await RootAwaitingItsMergeAsync(cal, issue, "STRAY", "sofa-stray", FakeGitHub.Cal, 430);

        var integratorRun = await RootsIntegratorStartedAsync(cal, project, rootPullRequest, "STRAY-1");
        await GrantOfAsync(integratorRun);
        var mainBefore = new string('8', 40);
        await GitHubWebhooks.PushedAsync(sofa, Demo, "refs/heads/main", mainBefore, new string('9', 40), FakeGitHub.AppBot);
        var undone = await EventuallyAsync(() => Task.FromResult(
            sofa.GitHub.RefChanges.FirstOrDefault(c => c.Ref == "refs/heads/main" && c.Body.Contains(mainBefore, StringComparison.Ordinal))));
        var waiting = await WorkItemUntilAsync(cal, project, "STRAY-1", w => w.Waiting?.Kind == "RunGoneWrong");

        Assert.Equal("PATCH", undone.Method);
        Assert.Equal(("AwaitsUser", "Integrate"), (waiting.State, waiting.Phase));
        Assert.Equal("Refused", waiting.Runs.Single(r => r.Phase == "Integrate").EndedAs);
    }

    private async Task SplitAsync(WebClientSignIn user, JsonElement project, long issue, string projectKey, string label, GitHubAccountOnFake by)
    {
        sofa.GitHub.Write(Demo, issue, "Add a settings page", "With a theme switch and a font-size choice.");
        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a settings page", label, by);
        await WorkItemUntilAsync(user, project, $"{projectKey}-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        await DecideAsync(user, project, $"{projectKey}-1", "phases/Plan/approval", new { });
        await EventuallyAsync(() => Task.FromResult(
            sofa.GitHub.RefChanges.SingleOrDefault(c => c is { Method: "POST" } && c.Ref == $"refs/heads/sofa/{projectKey}-1")));
        await GitHubWebhooks.PushedAsync(sofa, Demo, $"refs/heads/sofa/{projectKey}-1", NoCommit, FakeGitHub.MainHead, FakeGitHub.AppBot, created: true);
    }

    private async Task<(JsonElement Project, PullRequestOnFake RootPullRequest)> RootAwaitingItsMergeAsync(
        WebClientSignIn user, long issue, string projectKey, string label, GitHubAccountOnFake by, long firstPullRequest)
    {
        var project = await ProjectAsync(projectKey, label, new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = TwoChildren,
            ["Integrate"] = IntegratorTakesAWhile,
        }, specGate: "Auto");
        await SplitAsync(user, project, issue, projectKey, label, by);
        var root = $"{projectKey}-1";
        foreach (var (key, title, number) in new[] { ($"{projectKey}-2", "Settings page", firstPullRequest), ($"{projectKey}-3", "Theme switch", firstPullRequest + 1) })
        {
            await WorkItemUntilAsync(user, project, key, w => w.State == "AwaitsPullRequest");
            await OpenedIntoTheIntegrationBranchAsync(user, project, number, key, title, root);
            await sofa.GitHub.MergeAskedAsync(Demo, number, Cancellation);
            await MergedBySofaAsync(number, key, title, root);
            await WorkItemUntilAsync(user, project, key, w => w.State == "Done");
        }

        var rootPullRequest = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.PullRequestsOpenedBySofa
            .SingleOrDefault(p => p.HeadBranch == $"sofa/{root}")));
        await WorkItemUntilAsync(user, project, root, w => w is { State: "AwaitsPullRequest", Phase: "Integrate", PullRequest: not null });
        return (project, rootPullRequest);
    }

    private async Task<Guid> RootsIntegratorStartedAsync(WebClientSignIn user, JsonElement project, PullRequestOnFake rootPullRequest, string root)
    {
        sofa.GitHub.PullRequests[(Demo, rootPullRequest.Number)] = sofa.GitHub.PullRequests[(Demo, rootPullRequest.Number)] with { Mergeable = false };
        await GitHubWebhooks.PushedAsync(sofa, Demo, "refs/heads/main", new string('a', 40), new string('b', 40), FakeGitHub.Rae.Login);
        var integrating = await WorkItemUntilAsync(user, project, root, w => w is { Phase: "Integrate", State: "Running" });
        return integrating.Runs.Single(r => r.Phase == "Integrate").RunId;
    }

    private sealed record GrantOfARun(string OwnBranch, List<string> AlsoPushes);

    private async Task<GrantOfARun> GrantOfAsync(Guid runId) =>
        await EventuallyAsync(async () =>
        {
            await using var database = new NpgsqlConnection(await sofa.App.GetConnectionStringAsync("sofa", Cancellation));
            await database.OpenAsync(Cancellation);
            await using var query = new NpgsqlCommand("select own_branch, also_pushes from code.repository_grants where run_id = @run", database);
            query.Parameters.AddWithValue("run", runId);
            await using var read = await query.ExecuteReaderAsync(Cancellation);
            return await read.ReadAsync(Cancellation)
                ? new GrantOfARun(read.GetString(0), [.. read.GetFieldValue<string[]>(1)])
                : null;
        });
}
