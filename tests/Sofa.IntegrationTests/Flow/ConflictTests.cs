using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class ConflictTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;

    private readonly TestFlows _flows = new(sofa);
    private readonly TestIntegrationBranches _branches = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_unsplit_roots_pull_request_left_conflicting_by_a_merge_into_main_is_resolved_by_the_Integrator_without_a_User()
    {
        const long issue = 150;
        const long pull = 151;
        var (xan, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Xan, "Xan's key");
        var project = await _flows.ProjectAsync("CONF", "sofa-conf", new() { ["Triage"] = "STUB: outcome small" });
        sofa.GitHub.Write(Demo, issue, "Fix the header's title", "It says Sofaa.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Fix the header's title", "sofa-conf", FakeGitHub.Xan);
        await _flows.WorkItemUntilAsync(xan, project, "CONF-1", w => w.State == "AwaitsPullRequest");
        sofa.GitHub.PullRequests[(Demo, pull)] = new("CONF-1: Fix the title", "sofa/CONF-1", Merged: false, Closed: false);
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, pull, "opened", "CONF-1: Fix the title", "sofa/CONF-1");
        await _flows.WorkItemUntilAsync(xan, project, "CONF-1", w => w.PullRequest?.State == "Open");
        sofa.GitHub.PullRequests[(Demo, pull)] = new("CONF-1: Fix the title", "sofa/CONF-1", Merged: false, Closed: false, Mergeable: false, NotWorkedOutFor: 1);
        await GitHubWebhooks.PushedAsync(sofa, Demo, "refs/heads/main", new string('a', 40), new string('b', 40), FakeGitHub.Rae.Login);
        var integrating = await _flows.WorkItemUntilAsync(xan, project, "CONF-1", w => w.Runs.Any(r => r.Phase == "Integrate"));
        var integratorRun = integrating.Runs.Single(r => r.Phase == "Integrate").RunId;
        var grant = await _branches.GrantOfAsync(integratorRun);
        var brief = await _flows.BriefOfAsync(xan, integratorRun);
        sofa.GitHub.PullRequests[(Demo, pull)] = new("CONF-1: Fix the title", "sofa/CONF-1", Merged: false, Closed: false);
        var awaitingItsMergeAgain = await _flows.WorkItemUntilAsync(xan, project, "CONF-1",
            w => w.State == "AwaitsValidation" && w.Runs.Single(r => r.Phase == "Integrate").EndedAs is not null);
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, pull, "closed", "CONF-1: Fix the title", "sofa/CONF-1", merged: true);
        var done = await _flows.WorkItemUntilAsync(xan, project, "CONF-1", w => w.State == "Done");
        var inbox = await _flows.InboxUntilAsync(xan, items => items.Any(i => i.WorkItemKey == "CONF-1") ? null : items);

        Assert.Equal("sofa/CONF-1", grant.OwnBranch);
        Assert.Empty(grant.AlsoPushes);
        Assert.Contains("https://github.com/acme/demo/pull/151 no longer merges into the main branch", brief);
        Assert.Contains("Your own branch is the Integration branch, sofa/CONF-1", brief);
        Assert.Contains("`git merge origin/HEAD`", brief);
        Assert.Equal("Finished: integrated", awaitingItsMergeAgain.Runs.Single(r => r.Phase == "Integrate").EndedAs);
        Assert.Equal(("Validate", "Validation"), (awaitingItsMergeAgain.Phase, awaitingItsMergeAgain.Waiting?.Kind));
        Assert.DoesNotContain(inbox, i => i.WorkItemKey == "CONF-1");
        Assert.Equal(151L, done.PullRequest!.Number);
    }

    [Fact]
    public async Task A_child_left_conflicting_by_its_siblings_merge_is_resolved_by_the_Integrator_and_merged_without_a_new_Review_or_a_User()
    {
        const long issue = 340;
        var resolvedHead = new string('c', 40);
        var (ana, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Ana, "Ana's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("INTEG", "sofa-integ", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = TestIntegrationBranches.TwoChildren,
            ["Integrate"] = TestIntegrationBranches.IntegratorTakesAWhile,
        }, specGate: "Auto");
        await _branches.SplitAsync(ana, project, issue, "INTEG", "sofa-integ", FakeGitHub.Ana);
        await _flows.WorkItemUntilAsync(ana, project, "INTEG-2", w => w.State == "AwaitsPullRequest");
        await _flows.WorkItemUntilAsync(ana, project, "INTEG-3", w => w.State == "AwaitsPullRequest");

        await _branches.OpenedIntoTheIntegrationBranchAsync(ana, project, 410, "INTEG-2", "Settings page", "INTEG-1");
        await sofa.GitHub.MergeAskedAsync(Demo, 410);
        await _branches.OpenedIntoTheIntegrationBranchAsync(ana, project, 411, "INTEG-3", "Theme switch", "INTEG-1");
        await _flows.WorkItemUntilAsync(ana, project, "INTEG-3", w => w.State == "QueuedToMerge");
        sofa.GitHub.PullRequests[(Demo, 411)] = sofa.GitHub.PullRequests[(Demo, 411)] with { Mergeable = false };
        await _branches.MergedBySofaAsync(410, "INTEG-2", "Settings page", "INTEG-1");

        var integrating = await _flows.WorkItemUntilAsync(ana, project, "INTEG-3", w => w is { Phase: "Integrate", State: "Running" });
        var integratorRun = integrating.Runs.Single(r => r.Phase == "Integrate");
        var grant = await _branches.GrantOfAsync(integratorRun.RunId);
        var integratorBrief = await _flows.BriefOfAsync(ana, integratorRun.RunId);
        await GitHubWebhooks.PushedAsync(sofa, Demo, "refs/heads/sofa/INTEG-3", FakeGitHub.HeadOf(411), resolvedHead, FakeGitHub.AppBot);
        sofa.GitHub.PullRequests[(Demo, 411)] = sofa.GitHub.PullRequests[(Demo, 411)] with { Mergeable = true, HeadSha = resolvedHead };
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, 411, "synchronize", "INTEG-3: Theme switch", "sofa/INTEG-3", baseBranch: "sofa/INTEG-1",
            headSha: resolvedHead);
        var queuedAgain = await _flows.WorkItemUntilAsync(ana, project, "INTEG-3",
            w => w.State == "QueuedToMerge" && w.Runs.Single(r => r.Phase == "Integrate").EndedAs is not null);
        var mergeAtTheResolvedHead = await EventuallyAsync(() => Task.FromResult(
            sofa.GitHub.MergesAsked.FirstOrDefault(m => m is { Repository: Demo, Number: 411 } && m.Sha == resolvedHead)));
        await _branches.MergedBySofaAsync(411, "INTEG-3", "Theme switch", "INTEG-1");
        var done = await _flows.WorkItemUntilAsync(ana, project, "INTEG-3", w => w.State == "Done");

        var root = await _flows.WorkItemUntilAsync(ana, project, "INTEG-1", w => w is { State: "AwaitsValidation", PullRequest: not null });
        var inbox = await _flows.InboxAsync(ana);

        Assert.Equal("sofa/INTEG-3", grant.OwnBranch);
        Assert.Equal(["sofa/INTEG-1", "sofa/INTEG-2"], grant.AlsoPushes);
        Assert.Contains("## The conflict to resolve", integratorBrief);
        Assert.Contains("https://github.com/acme/demo/pull/411 no longer merges into its Integration branch, sofa/INTEG-1", integratorBrief);
        Assert.Contains("`git merge origin/sofa/INTEG-1`", integratorBrief);
        Assert.Equal("Finished: integrated", queuedAgain.Runs.Single(r => r.Phase == "Integrate").EndedAs);
        Assert.Equal(resolvedHead, mergeAtTheResolvedHead.Sha);
        Assert.Equal(["Implement", "Review", "Review", "Integrate"], done.Runs.Select(r => r.Phase));
        Assert.DoesNotContain(sofa.GitHub.RefChanges, c => c.Ref == "refs/heads/sofa/INTEG-3");
        Assert.DoesNotContain(inbox, i => i.WorkItemKey is "INTEG-2" or "INTEG-3" || (i.WorkItemKey == "INTEG-1" && i.Kind != "Validation"));
        Assert.Equal("Validate", root.Phase);
        Assert.DoesNotContain(root.Runs, r => r.Phase == "Integrate");
    }
}
