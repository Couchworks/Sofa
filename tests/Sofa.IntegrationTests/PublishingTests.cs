using Sofa.Contracts;
using Sofa.IntegrationTests.Flow;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests;

public class PublishingTests(SofaApp sofa)
{
    private const string Publish = "acme/publish";
    private const string Moved = "acme/moved";
    private const string Rules = "acme/rules";
    private const string StoredInTheBrowser = "Saved filters live in the browser's storage";
    private const string NamedByTheUser = "A saved filter is named by the User";
    private const string TheListPath = "docs/adr/0001-the-list-keeps-its-filters-in-the-address.md";
    private const string TheList = "# The list keeps its filters in the address\n\nA filter is part of the address, so a link keeps it.\n";
    private const string Glossary = "## Language\n\n**Item**:\nA thing on the list.\n_Avoid_: entry, row\n\n**Filter**:\nWhat narrows the list.\n_Avoid_: query\n";
    private const string Knowledge = "sofa/knowledge/";
    private const string NoCommit = "0000000000000000000000000000000000000000";

    private static readonly Dictionary<string, string> Seeded = new()
    {
        ["CONTEXT.md"] = Glossary,
        [TheListPath] = TheList,
        ["src/index.js"] = "console.log('the list');\n",
    };

    private readonly TestProposals _proposals = new(sofa);

    [Fact]
    public async Task Approving_a_plan_Publishes_what_it_left_ticked_in_a_pull_request_Sofa_merges_and_the_issue_gets_a_Report_linking_each_file()
    {
        const long issue = 2701;
        var flows = new TestFlows(sofa, Publish);
        var seeded = sofa.GitHub.CommitToMain(Publish, Seeded);
        var (lux, _) = await flows.UserWithARunnerAsync(FakeGitHub.Lux, "Lux's key");
        var project = await flows.ProjectAsync("PUBLISH", "sofa-publish", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = $"STUB: propose decision {StoredInTheBrowser} superseding 1\nSTUB: propose term Filter redefining Filter\nSTUB: drop the proposals",
        }, specGate: "Auto");
        await _proposals.KeepingKnowledgeAsync(project);
        sofa.GitHub.Write(Publish, issue, "Let a User save a filter and pick it again", "Save the filter, pick it later.");

        await GitHubWebhooks.LabeledAsync(sofa, Publish, issue, "Let a User save a filter and pick it again", "sofa-publish", FakeGitHub.Lux);
        await flows.WorkItemUntilAsync(lux, project, "PUBLISH-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        await EventuallyAsync(async () => await _proposals.OfAWorkItemAsync(lux, "PUBLISH", "PUBLISH-1") is { Count: 2 } all && all.All(p => p.WaitsAtTheGate) ? all : null);
        using var approving = await flows.DecideAsync(lux, project, "PUBLISH-1", "phases/Plan/approval", new { heldBack = Array.Empty<Guid>() });
        var opened = await PublishOpenedAsync(Publish);
        var commit = sofa.GitHub.GitData.CommitsMade.Single(c => c.Repository == Publish);
        var mergeAsked = await sofa.GitHub.MergeAskedAsync(Publish, opened.Number);
        var codesOwn = ServiceLogs.LoggedAsync(sofa, SofaServices.Code,
            line => line.Contains($"The push to refs/heads/{opened.HeadBranch} in {Publish} is Code's own", StringComparison.Ordinal));
        await GitHubWebhooks.PushedAsync(sofa, Publish, $"refs/heads/{opened.HeadBranch}", NoCommit, commit.Sha, FakeGitHub.AppBot, created: true);
        await codesOwn;
        var awaitingTheMerge = await EventuallyAsync(async () =>
            await _proposals.OfAWorkItemAsync(lux, "PUBLISH", "PUBLISH-1") is { } all && all.All(p => p.PullRequestUrl == opened.Url) ? all : null);
        var mergeCommit = sofa.GitHub.MergeIntoMain(Publish, opened.Number);
        var published = await EventuallyAsync(async () =>
            await _proposals.OfAWorkItemAsync(lux, "PUBLISH", "PUBLISH-1") is { } all && all.All(p => p.State == "Published") ? all : null);
        var report = await flows.ReportOnAsync(issue, "Published");
        var keptAsAWorkItems = await sofa.Database.ScalarAsync<long>(
            "select count(*) from code.pull_requests where repository = @repository and number = @number", ("repository", Publish), ("number", opened.Number));

        Assert.True(approving.IsSuccessStatusCode, await approving.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(("Publish PUBLISH-1's 2 decisions and Terms", "main"), (opened.Title, opened.BaseBranch));
        Assert.Contains("- Decision: Saved filters live in the browser's storage, in `docs/adr/0002-saved-filters-live-in-the-browsers-storage.md`", opened.Body);
        Assert.Equal([seeded], commit.Parents);
        Assert.Equal((opened.Title, commit.Sha), (commit.Message, opened.HeadSha));
        Assert.StartsWith("# Saved filters live in the browser's storage\n\nThe stub needed to decide: Saved filters live in the browser's storage.\n\n",
            commit.Files["docs/adr/0002-saved-filters-live-in-the-browsers-storage.md"]);
        Assert.Equal(TheList.Replace("\n\n", "\n\nSuperseded by ADR 0002.\n\n", StringComparison.Ordinal), commit.Files[TheListPath]);
        Assert.Equal(Glossary.Replace("What narrows the list.\n_Avoid_: query", "What the stub calls Filter.\n_Avoid_: thing", StringComparison.Ordinal),
            commit.Files["CONTEXT.md"]);
        Assert.Equal(Seeded["src/index.js"], commit.Files["src/index.js"]);
        Assert.Equal((commit.Sha, "default"), (mergeAsked.Sha, mergeAsked.MergeAction));
        Assert.All(awaitingTheMerge, p => Assert.Equal("Accepted", p.State));
        Assert.All(published, p => Assert.Equal(opened.Url, p.PullRequestUrl));
        Assert.Contains($"merged with {opened.Url}:", report.Body);
        Assert.Contains("- Decision: Saved filters live in the browser's storage, in [docs/adr/0002-saved-filters-live-in-the-browsers-storage.md]"
            + $"(https://github.com/{Publish}/blob/{mergeCommit}/docs/adr/0002-saved-filters-live-in-the-browsers-storage.md)", report.Body);
        Assert.Contains($"- Term: Filter, in [CONTEXT.md](https://github.com/{Publish}/blob/{mergeCommit}/CONTEXT.md)", report.Body);
        Assert.Equal(0, keptAsAWorkItems);
        Assert.DoesNotContain(sofa.GitHub.RefChanges, c => c.Repository == Publish && c.Ref == $"refs/heads/{opened.HeadBranch}" && c.Method != "POST");
    }

    [Fact]
    public async Task A_main_branch_moved_before_a_Publish_merges_has_Sofa_close_it_and_write_the_decision_again_renumbered_from_the_new_head()
    {
        const long issue = 2702;
        var flows = new TestFlows(sofa, Moved);
        sofa.GitHub.CommitToMain(Moved, Seeded);
        var (mel, _) = await flows.UserWithARunnerAsync(FakeGitHub.Mel, "Mel's key");
        var project = await flows.ProjectAsync("MOVED", "sofa-moved", new()
        {
            ["Triage"] = "STUB: outcome small",
            ["Plan"] = $"STUB: propose decision {StoredInTheBrowser}\nSTUB: propose decision {NamedByTheUser}",
        });
        await _proposals.KeepingKnowledgeAsync(project);
        sofa.GitHub.Write(Moved, issue, "Let a User save a filter", "Save the filter to pick it later.");

        await GitHubWebhooks.LabeledAsync(sofa, Moved, issue, "Let a User save a filter", "sofa-moved", FakeGitHub.Mel);
        await flows.WorkItemUntilAsync(mel, project, "MOVED-1", w => w.Phase != "Triage");
        var proposed = await EventuallyAsync(async () => await _proposals.OfAWorkItemAsync(mel, "MOVED", "MOVED-1") is { Count: 2 } both ? both : null);
        using var acceptingTheFirst = await _proposals.AcceptAsync(mel, proposed.Single(p => p.Title == StoredInTheBrowser).Id, new { });
        var first = await PublishOpenedAsync(Moved);
        await sofa.GitHub.MergeAskedAsync(Moved, first.Number);
        using var acceptingTheSecond = await _proposals.AcceptAsync(mel, proposed.Single(p => p.Title == NamedByTheUser).Id, new { });
        var second = await PublishOpenedAsync(Moved, after: first);
        var movedTo = sofa.GitHub.MergeIntoMain(Moved, first.Number);
        var again = await PublishOpenedAsync(Moved, after: second);
        var writtenAgain = sofa.GitHub.GitData.CommitsMade.Single(c => c.Sha == again.HeadSha);
        await sofa.GitHub.MergeAskedAsync(Moved, again.Number);
        var withdrawn = sofa.GitHub.PullRequests[(Moved, second.Number)];
        sofa.GitHub.MergeIntoMain(Moved, again.Number);
        var published = await EventuallyAsync(async () =>
            await _proposals.OfAWorkItemAsync(mel, "MOVED", "MOVED-1") is { } both && both.All(p => p.State == "Published") ? both : null);
        var reports = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.CommentsOn(Moved, issue)
            .Where(c => c.Body.StartsWith("### Published · MOVED-1", StringComparison.Ordinal)).ToList() is { Count: 2 } both ? both : null));

        Assert.True(acceptingTheFirst.IsSuccessStatusCode && acceptingTheSecond.IsSuccessStatusCode);
        Assert.Contains("docs/adr/0002-saved-filters-live-in-the-browsers-storage.md", sofa.GitHub.GitData.CommitsMade.Single(c => c.Sha == first.HeadSha).Files.Keys);
        Assert.Contains("docs/adr/0002-a-saved-filter-is-named-by-the-user.md", sofa.GitHub.GitData.CommitsMade.Single(c => c.Sha == second.HeadSha).Files.Keys);
        Assert.True(withdrawn.Closed && !withdrawn.Merged);
        Assert.Contains(sofa.GitHub.RefChanges, c => c.Repository == Moved && c.Ref == $"refs/heads/{second.HeadBranch}" && c.Method == "DELETE");
        Assert.DoesNotContain(sofa.GitHub.MergesAsked, m => m.Repository == Moved && m.Number == second.Number);
        Assert.Equal([movedTo], writtenAgain.Parents);
        Assert.Contains("docs/adr/0002-saved-filters-live-in-the-browsers-storage.md", writtenAgain.Files.Keys);
        Assert.StartsWith("# A saved filter is named by the User\n\n", writtenAgain.Files["docs/adr/0003-a-saved-filter-is-named-by-the-user.md"]);
        Assert.DoesNotContain("docs/adr/0002-a-saved-filter-is-named-by-the-user.md", writtenAgain.Files.Keys);
        Assert.Equal(again.Url, published.Single(p => p.Title == NamedByTheUser).PullRequestUrl);
        Assert.Contains(reports, r => r.Body.Contains("docs/adr/0003-a-saved-filter-is-named-by-the-user.md", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_merge_GitHub_refuses_waits_in_the_Admins_Inbox_until_a_User_merges_the_Publish_on_GitHub()
    {
        const long issue = 2703;
        var flows = new TestFlows(sofa, Rules);
        sofa.GitHub.CommitToMain(Rules, Seeded);
        sofa.GitHub.MergesRefusedIn[Rules] = "At least 1 approving review is required by reviewers with write access.";
        var (nik, _) = await flows.UserWithARunnerAsync(FakeGitHub.Nik, "Nik's key");
        var project = await flows.ProjectAsync("RULES", "sofa-rules", new()
        {
            ["Triage"] = "STUB: outcome small",
            ["Plan"] = $"STUB: propose decision {StoredInTheBrowser}",
        });
        await _proposals.KeepingKnowledgeAsync(project);
        sofa.GitHub.Write(Rules, issue, "Let a User save a filter", "Save the filter to pick it later.");

        await GitHubWebhooks.LabeledAsync(sofa, Rules, issue, "Let a User save a filter", "sofa-rules", FakeGitHub.Nik);
        await flows.WorkItemUntilAsync(nik, project, "RULES-1", w => w.Phase != "Triage");
        var proposed = await EventuallyAsync(async () => await _proposals.OfAWorkItemAsync(nik, "RULES", "RULES-1") is [var one] ? one : null);
        using var accepting = await _proposals.AcceptAsync(nik, proposed.Id, new { });
        var opened = await PublishOpenedAsync(Rules);
        using var ada = await sofa.AdaSignedInAsync(TestContext.Current.CancellationToken);
        var refused = await flows.InboxUntilAsync(ada, items => items.SingleOrDefault(i => i is { Kind: "PublishRefused", WorkItemKey: "RULES-1" }));
        var stillAccepted = Assert.Single(await _proposals.OfAWorkItemAsync(nik, "RULES", "RULES-1"));
        var mergeCommit = sofa.GitHub.MergeIntoMain(Rules, opened.Number);
        await GitHubWebhooks.PullRequestAsync(sofa, Rules, opened.Number, "closed", opened.Title, opened.HeadBranch, merged: true,
            headSha: opened.HeadSha, mergeCommitSha: mergeCommit, mergedBy: FakeGitHub.Nik);
        var published = await EventuallyAsync(async () =>
            await _proposals.OfAWorkItemAsync(nik, "RULES", "RULES-1") is [{ State: "Published" } one] ? one : null);
        var report = await flows.ReportOnAsync(issue, "Published");
        var inboxOnceMerged = await flows.InboxUntilAsync(ada, items => items.Any(i => i is { Kind: "PublishRefused", WorkItemKey: "RULES-1" }) ? null : items);

        Assert.True(accepting.IsSuccessStatusCode);
        Assert.Equal(("Not Published: Publish RULES-1's decision: Saved filters live in the browser's storage", opened.Url), (refused.Title, refused.Url));
        Assert.StartsWith("Sofa couldn't merge it: GitHub answered 405 to merging it:", refused.Detail);
        Assert.Contains("At least 1 approving review is required", refused.Detail);
        Assert.Equal(("Accepted", opened.Url), (stillAccepted.State, stillAccepted.PullRequestUrl));
        Assert.Equal(opened.Url, published.PullRequestUrl);
        Assert.Contains($"https://github.com/{Rules}/blob/{mergeCommit}/docs/adr/0002-saved-filters-live-in-the-browsers-storage.md", report.Body);
        Assert.DoesNotContain(inboxOnceMerged, i => i.Kind == "PublishRefused" && i.WorkItemKey == "RULES-1");
    }

    private Task<PullRequestOnFake> PublishOpenedAsync(string repository, PullRequestOnFake? after = null) =>
        EventuallyAsync(() => Task.FromResult(sofa.GitHub.PullRequestsOpenedBySofa
            .Where(p => p.Url.Contains($"/{repository}/pull/", StringComparison.Ordinal) && p.HeadBranch.StartsWith(Knowledge, StringComparison.Ordinal))
            .FirstOrDefault(p => after is null || p.Number > after.Number)));
}
