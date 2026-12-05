using System.Text.Json;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class RootConflictTests(SofaApp sofa)
{
    private const string Api = "acme/api";

    private readonly TestFlows _flows = new(sofa, Api);
    private readonly TestIntegrationBranches _branches = new(sofa, Api);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_roots_pull_request_left_conflicting_by_the_main_branch_is_resolved_by_the_Integrator_pushing_the_Integration_branch_without_a_User()
    {
        const long issue = 350;
        var resolvedHead = new string('d', 40);
        var (ben, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Ben, "Ben's key", runsAtOnce: 3);
        var (project, rootPullRequest) = await RootAwaitingItsMergeAsync(ben, issue, "ROOTC", "sofa-rootc", FakeGitHub.Ben, 420);

        var integratorRun = await RootsIntegratorStartedAsync(ben, project, rootPullRequest, "ROOTC-1");
        var grant = await _branches.GrantOfAsync(integratorRun);
        var integratorBrief = await _flows.BriefOfAsync(ben, integratorRun);
        await GitHubWebhooks.PushedAsync(sofa, Api, "refs/heads/sofa/ROOTC-1", sofa.GitHub.HeadOfBranch(Api, "sofa/ROOTC-1"), resolvedHead,
            FakeGitHub.AppBot);
        await GitHubWebhooks.PushedAsync(sofa, Api, "refs/heads/sofa/ROOTC-2", FakeGitHub.HeadOf(420), new string('f', 40), FakeGitHub.AppBot);
        sofa.GitHub.PullRequests[(Api, rootPullRequest.Number)] = sofa.GitHub.PullRequests[(Api, rootPullRequest.Number)] with
        {
            Mergeable = true,
            HeadSha = resolvedHead,
        };
        await GitHubWebhooks.PullRequestAsync(sofa, Api, rootPullRequest.Number, "synchronize", rootPullRequest.Title, "sofa/ROOTC-1",
            headSha: resolvedHead);
        var awaitingItsMergeAgain = await _flows.WorkItemUntilAsync(ben, project, "ROOTC-1",
            w => w.State == "AwaitsValidation" && w.Runs.Single(r => r.Phase == "Integrate").EndedAs is not null);
        await GitHubWebhooks.PullRequestAsync(sofa, Api, rootPullRequest.Number, "closed", rootPullRequest.Title, "sofa/ROOTC-1", merged: true);
        var done = await _flows.WorkItemUntilAsync(ben, project, "ROOTC-1", w => w.State == "Done");
        var inbox = await _flows.InboxUntilAsync(ben, items => items.Any(i => i.WorkItemKey == "ROOTC-1") ? null : items);

        Assert.Equal("sofa/ROOTC-1", grant.OwnBranch);
        Assert.Equal(["sofa/ROOTC-2", "sofa/ROOTC-3"], grant.AlsoPushes);
        Assert.Contains($"{rootPullRequest.Url} no longer merges into the main branch", integratorBrief);
        Assert.Contains("Your own branch is the Integration branch, sofa/ROOTC-1", integratorBrief);
        Assert.Contains("`git merge origin/HEAD`", integratorBrief);
        Assert.Equal("Finished: integrated", awaitingItsMergeAgain.Runs.Single(r => r.Phase == "Integrate").EndedAs);
        Assert.Equal(("Validate", "Validation"), (awaitingItsMergeAgain.Phase, awaitingItsMergeAgain.Waiting?.Kind));
        Assert.DoesNotContain(sofa.GitHub.RefChanges, c => c.Ref is "refs/heads/sofa/ROOTC-1" && c.Method is "PATCH" or "DELETE");
        Assert.DoesNotContain(sofa.GitHub.RefChanges, c => c.Ref is "refs/heads/sofa/ROOTC-2");
        Assert.DoesNotContain(inbox, i => i.WorkItemKey == "ROOTC-1");
        Assert.Equal("Done", done.State);
    }

    [Fact]
    public async Task An_Integrators_push_outside_its_Integration_branch_and_its_Requests_children_is_undone_and_ends_it_waiting_for_a_User()
    {
        const long issue = 360;
        var (cal, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Cal, "Cal's key", runsAtOnce: 3);
        var (project, rootPullRequest) = await RootAwaitingItsMergeAsync(cal, issue, "STRAY", "sofa-stray", FakeGitHub.Cal, 430);

        var integratorRun = await RootsIntegratorStartedAsync(cal, project, rootPullRequest, "STRAY-1");
        await _branches.GrantOfAsync(integratorRun);
        var mainBefore = new string('8', 40);
        await GitHubWebhooks.PushedAsync(sofa, Api, "refs/heads/main", mainBefore, new string('9', 40), FakeGitHub.AppBot);
        var undone = await EventuallyAsync(() => Task.FromResult(
            sofa.GitHub.RefChanges.FirstOrDefault(c => c.Ref == "refs/heads/main" && c.Body.Contains(mainBefore, StringComparison.Ordinal))));
        var waiting = await _flows.WorkItemUntilAsync(cal, project, "STRAY-1", w => w.Waiting?.Kind == "RunGoneWrong");

        Assert.Equal("PATCH", undone.Method);
        Assert.Equal(("AwaitsUser", "Integrate"), (waiting.State, waiting.Phase));
        Assert.Equal("Refused", waiting.Runs.Single(r => r.Phase == "Integrate").EndedAs);
    }

    private async Task<(JsonElement Project, PullRequestOnFake RootPullRequest)> RootAwaitingItsMergeAsync(
        WebClientSignIn user, long issue, string projectKey, string label, GitHubAccountOnFake by, long firstPullRequest)
    {
        var project = await _flows.ProjectAsync(projectKey, label, new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = TestIntegrationBranches.TwoChildren,
            ["Integrate"] = TestIntegrationBranches.IntegratorTakesAWhile,
        }, specGate: "Auto");
        await _branches.SplitAsync(user, project, issue, projectKey, label, by);
        var root = $"{projectKey}-1";
        foreach (var (key, title, number) in new[] { ($"{projectKey}-2", "Settings page", firstPullRequest), ($"{projectKey}-3", "Theme switch", firstPullRequest + 1) })
        {
            await _flows.WorkItemUntilAsync(user, project, key, w => w.State == "AwaitsPullRequest");
            await _branches.OpenedIntoTheIntegrationBranchAsync(user, project, number, key, title, root);
            await sofa.GitHub.MergeAskedAsync(Api, number);
            await _branches.MergedBySofaAsync(number, key, title, root);
            await _flows.WorkItemUntilAsync(user, project, key, w => w.State == "Done");
        }

        var rootPullRequest = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.PullRequestsOpenedBySofa
            .SingleOrDefault(p => p.HeadBranch == $"sofa/{root}")));
        await _flows.WorkItemUntilAsync(user, project, root, w => w is { State: "AwaitsValidation", Phase: "Validate", PullRequest: not null });
        return (project, rootPullRequest);
    }

    private async Task<Guid> RootsIntegratorStartedAsync(WebClientSignIn user, JsonElement project, PullRequestOnFake rootPullRequest, string root)
    {
        sofa.GitHub.PullRequests[(Api, rootPullRequest.Number)] = sofa.GitHub.PullRequests[(Api, rootPullRequest.Number)] with { Mergeable = false };
        await GitHubWebhooks.PushedAsync(sofa, Api, "refs/heads/main", new string('a', 40), new string('b', 40), FakeGitHub.Rae.Login);
        var integrating = await _flows.WorkItemUntilAsync(user, project, root, w => w is { Phase: "Integrate", State: "Running" });
        return integrating.Runs.Single(r => r.Phase == "Integrate").RunId;
    }
}
