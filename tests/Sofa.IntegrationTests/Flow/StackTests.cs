using System.Text.Json;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class StackTests(SofaApp sofa)
{
    private const string Stacks = "acme/stacks";

    private readonly TestFlows _flows = new(sofa, Stacks);
    private readonly TestBlocks _blocks = new(sofa, new TestFlows(sofa, Stacks));

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Accepting_the_lower_Request_of_a_Stack_merges_it_alone_and_the_upper_keeps_waiting_for_its_own_Validation()
    {
        var lower = new InTheStack("STKL-1", 2301, 2311, new string('4', 39) + "a");
        var upper = new InTheStack("STKL-2", 2302, 2312, new string('4', 39) + "b");
        var (bex, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Bex, "Bex's key");
        var project = await StackOfTwoAsync(bex, "STKL", FakeGitHub.Bex, lower, upper);

        using var accepted = await _flows.DecideAsync(bex, project, lower.Key, "validation/accept", new { head = lower.Head });
        await sofa.GitHub.MergeAskedAsync(Stacks, lower.PullRequest);
        sofa.GitHub.Merge(Stacks, lower.PullRequest);
        var lowerDone = await _flows.WorkItemUntilAsync(bex, project, lower.Key, w => w.State == "Done");
        var upperWaiting = await _flows.WorkItemUntilAsync(bex, project, upper.Key, w => w.Stack?.Below.SingleOrDefault()?.State == "Done");

        Assert.True(accepted.IsSuccessStatusCode, await accepted.Content.ReadAsStringAsync(Cancellation));
        Assert.Equal(("Accepted", null), (lowerDone.Validation!.Standing, lowerDone.Validation.Accept!.With));
        Assert.Equal(new StackedRequest(upper.Key, "Remember the theme", "AwaitsValidation", "Validate", false, null), Assert.Single(lowerDone.Stack!.Above));
        Assert.Equal(new StackedRequest(lower.Key, "Add a theme switch", "Done", "Validate", true, null), Assert.Single(upperWaiting.Stack!.Below));
        Assert.Equal(("AwaitsValidation", "Validation"), (upperWaiting.State, upperWaiting.Waiting!.Kind));
        Assert.Null(upperWaiting.Validation!.Accept);
        Assert.DoesNotContain(sofa.GitHub.MergesAsked, m => m.Repository == Stacks && m.Number == upper.PullRequest);
    }

    [Fact]
    public async Task Accepting_the_upper_Request_accepts_the_Stack_merging_its_pull_request_alone_and_closing_the_lower_ones_naming_the_merge()
    {
        var lower = new InTheStack("STKA-1", 2321, 2331, new string('5', 39) + "a");
        var upper = new InTheStack("STKA-2", 2322, 2332, new string('5', 39) + "b");
        var (cid, cidId) = await _flows.UserWithARunnerAsync(FakeGitHub.Cid, "Cid's key");
        var project = await StackOfTwoAsync(cid, "STKA", FakeGitHub.Cid, lower, upper);

        using var accepted = await _flows.DecideAsync(cid, project, upper.Key, "validation/accept", new { head = upper.Head });
        var acceptedWithIt = await _flows.WorkItemUntilAsync(cid, project, lower.Key, w => w.State == "AwaitsTheStack");
        var mergeAsked = await sofa.GitHub.MergeAskedAsync(Stacks, upper.PullRequest);
        var inboxWhileMerging = await _flows.InboxAsync(cid);
        sofa.GitHub.Merge(Stacks, upper.PullRequest);
        var upperDone = await _flows.WorkItemUntilAsync(cid, project, upper.Key, w => w.State == "Done");
        var lowerDone = await _flows.WorkItemUntilAsync(cid, project, lower.Key, w => w.State == "Done");
        var lowerClosed = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.PullRequests[(Stacks, lower.PullRequest)] is { Closed: true } closed ? closed : null));
        var closingComment = Assert.Single(sofa.GitHub.CommentsOn(Stacks, lower.PullRequest));
        var acceptedReport = await _flows.ReportOnAsync(lower.Issue, "Accepted");
        var mergedReport = await _flows.ReportOnAsync(lower.Issue, "Merged");

        Assert.True(accepted.IsSuccessStatusCode, await accepted.Content.ReadAsStringAsync(Cancellation));
        Assert.Equal((upper.Key, cidId, lower.Head), (acceptedWithIt.Validation!.Accept!.With, acceptedWithIt.Validation.Accept.ByUserId, acceptedWithIt.Validation.Accept.Head));
        Assert.Equal(upper.Head, mergeAsked.Sha);
        Assert.DoesNotContain(inboxWhileMerging, i => i.WorkItemKey == lower.Key);
        Assert.Contains($"Closes #{lower.Issue}", sofa.GitHub.PullRequests[(Stacks, upper.PullRequest)].Body);
        Assert.Equal("Accepted", upperDone.Validation!.Standing);
        Assert.Equal(("Accepted", upper.Key), (lowerDone.Validation!.Standing, lowerDone.Validation.Accept!.With));
        Assert.False(lowerClosed.Merged);
        Assert.Contains($"merge of {upper.Key}'s pull request https://github.com/{Stacks}/pull/{upper.PullRequest}", closingComment.Body);
        Assert.Contains($"with {upper.Key}, above it in its Stack", acceptedReport.Body);
        Assert.Contains($"https://github.com/{Stacks}/pull/{upper.PullRequest} is merged, so {lower.Key} is done, Accepted by", mergedReport.Body);
        Assert.DoesNotContain(sofa.GitHub.MergesAsked, m => m.Repository == Stacks && m.Number == lower.PullRequest);
    }

    private async Task<JsonElement> StackOfTwoAsync(WebClientSignIn user, string key, GitHubAccountOnFake by, InTheStack lower, InTheStack upper)
    {
        var label = $"sofa-{key.ToLowerInvariant()}";
        var project = await _flows.ProjectAsync(key, label, new() { ["Triage"] = "STUB: outcome small", ["Plan"] = TestBlocks.AsksAtPlan });
        await _blocks.LabelledAsync(user, project, lower.Issue, "Add a theme switch", label, by, lower.Key);
        await _blocks.LabelledAsync(user, project, upper.Issue, "Remember the theme", label, by, upper.Key);
        using var added = await _flows.DecideAsync(user, project, upper.Key, "blocks", new { blockedBy = lower.Key });
        Assert.True(added.IsSuccessStatusCode, await added.Content.ReadAsStringAsync(Cancellation));
        await _blocks.AnsweredAsync(user, project, upper.Key);
        await _flows.WorkItemUntilAsync(user, project, upper.Key, w => w is { State: "Blocked", Phase: "Plan" });
        await _blocks.AnsweredAsync(user, project, lower.Key);
        sofa.GitHub.PushBranch(Stacks, $"sofa/{lower.Key}", lower.Head);
        await _flows.PullRequestOpenedAsync(user, project, lower.Key, lower.PullRequest, lower.Head);
        await _flows.WorkItemUntilAsync(user, project, lower.Key, w => w is { State: "AwaitsValidation", Phase: "Validate" });
        await _blocks.MadeOnItsBlockerAsync(upper.Key);
        await _flows.PullRequestOpenedAsync(user, project, upper.Key, upper.PullRequest, upper.Head);
        await _flows.WorkItemUntilAsync(user, project, upper.Key, w => w is { State: "AwaitsValidation", Phase: "Validate" });
        return project;
    }

    private sealed record InTheStack(string Key, long Issue, long PullRequest, string Head);
}
