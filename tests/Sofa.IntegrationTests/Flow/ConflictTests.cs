using System.Net;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class ConflictTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;

    private readonly TestFlows _flows = new(sofa);
    private readonly TestIntegrationBranches _branches = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_pull_request_left_conflicting_by_a_merge_into_main_waits_in_the_Inbox_and_Resolve_sends_it_back_to_the_Builder()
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
        var conflicting = await _flows.WorkItemUntilAsync(xan, project, "CONF-1", w => w.Waiting?.Kind == "PullRequestConflicting");
        var inTheInbox = await _flows.InboxUntilAsync(xan, items => items.SingleOrDefault(i => i.Kind == "PullRequestConflicting"));

        var resolving = await _flows.DecideAsync(xan, project, "CONF-1", "pull-request/resolution", new { });
        var resolved = await _flows.WorkItemUntilAsync(xan, project, "CONF-1",
            w => w.State == "AwaitsPullRequest" && w.Runs.Count(r => r.Phase == "Implement") == 2);
        var brief = await _flows.BriefOfAsync(xan, resolved.Runs.Last(r => r.Phase == "Implement").RunId);
        sofa.GitHub.PullRequests[(Demo, pull)] = new("CONF-1: Fix the title", "sofa/CONF-1", Merged: false, Closed: false);
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, pull, "synchronize", "CONF-1: Fix the title", "sofa/CONF-1");
        await GitHubWebhooks.PullRequestAsync(sofa, Demo, pull, "closed", "CONF-1: Fix the title", "sofa/CONF-1", merged: true);
        var done = await _flows.WorkItemUntilAsync(xan, project, "CONF-1", w => w.State == "Done");
        var inboxOnceDone = await _flows.InboxUntilAsync(xan, items => items.Any(i => i.Title.StartsWith("CONF-1", StringComparison.Ordinal)) ? null : items);

        Assert.Equal(("AwaitsUser", "Review"), (conflicting.State, conflicting.Phase));
        Assert.Contains("https://github.com/acme/demo/pull/151 conflicts with the main branch", conflicting.Waiting!.Why);
        Assert.Equal("https://github.com/acme/demo/pull/151", inTheInbox.Url);
        Assert.Equal(HttpStatusCode.OK, resolving.StatusCode);
        Assert.Contains("## Resolving a conflict", brief);
        Assert.Contains("https://github.com/acme/demo/pull/151 conflicts with the main branch", brief);
        Assert.Equal(151L, done.PullRequest!.Number);
        Assert.DoesNotContain(inboxOnceDone, i => i.Title.StartsWith("CONF-1", StringComparison.Ordinal));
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
        await sofa.GitHub.MergeAskedAsync(Demo, 410, Cancellation);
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

        var root = await _flows.WorkItemUntilAsync(ana, project, "INTEG-1", w => w is { State: "AwaitsPullRequest", PullRequest: not null });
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
        Assert.DoesNotContain(inbox, i => i.WorkItemKey is "INTEG-1" or "INTEG-2" or "INTEG-3");
        Assert.Equal("Integrate", root.Phase);
        Assert.DoesNotContain(root.Runs, r => r.Phase == "Integrate");
    }
}
