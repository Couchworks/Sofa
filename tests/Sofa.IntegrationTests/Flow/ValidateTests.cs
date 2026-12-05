using System.Text.Json;
using Sofa.Contracts;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class ValidateTests(SofaApp sofa)
{
    private const string Valid = "acme/valid";
    private const string Small = "STUB: outcome small";

    private readonly TestFlows _flows = new(sofa, Valid);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Under_Gated_a_showcased_root_waits_in_Validate_in_every_Project_Users_Inbox_and_an_Accept_has_Sofa_merge_it_at_the_head_shown()
    {
        const long issue = 1001;
        const long pullRequest = 1002;
        const string head = "7a11000000000000000000000000000000000001";
        var (uli, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Uli, "Uli's key");
        var project = await _flows.ProjectAsync("VALG", "sofa-valg", new() { ["Triage"] = Small }, previewEnvironment: "preview");
        sofa.GitHub.Deployments.Deploy(Valid, head, "success", "https://7a11.sofa-valid.pages.dev");
        await LabelledAsync(issue, "sofa-valg", FakeGitHub.Uli);
        await PullRequestOpenedAsync(uli, project, "VALG-1", pullRequest, head);

        var awaiting = await _flows.WorkItemUntilAsync(uli, project, "VALG-1", w => w.State == "AwaitsValidation");
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        var validate = await _flows.InboxUntilAsync(ada, items => items.FirstOrDefault(i => i.Kind == "Validation" && i.WorkItemKey == "VALG-1"));
        using var accepted = await _flows.DecideAsync(ada, project, "VALG-1", "validation/accept", new { head });
        var mergeAsked = await sofa.GitHub.MergeAskedAsync(Valid, pullRequest);
        var merging = await _flows.InboxUntilAsync(uli, items => items.FirstOrDefault(i => i.Kind == "AcceptedToMerge" && i.WorkItemKey == "VALG-1"));
        var mergeCommit = sofa.GitHub.Merge(Valid, pullRequest);
        var done = await _flows.WorkItemUntilAsync(uli, project, "VALG-1", w => w.State == "Done");
        var codesOwn = ServiceLogs.LoggedAsync(sofa, SofaServices.Code,
            line => line.Contains($"The push to refs/heads/main in {Valid} is Code's own", StringComparison.Ordinal));
        await GitHubWebhooks.PushedAsync(sofa, Valid, "refs/heads/main", FakeGitHub.MainHead, mergeCommit, FakeGitHub.AppBot);
        await codesOwn;
        var acceptedReport = await _flows.ReportOnAsync(issue, "Accepted");
        var mergedReport = await _flows.ReportOnAsync(issue, "Merged");
        var inboxAfterwards = await _flows.InboxAsync(ada);

        Assert.Equal(("Validate", head, "Gated", false), (awaiting.Phase, awaiting.Validation!.Head, awaiting.Validation.Mode, awaiting.Validation.ModeChosenForTheRequest));
        Assert.Equal("Validate VALG-1: Add a theme switch", validate.Title);
        Assert.True(accepted.IsSuccessStatusCode, await accepted.Content.ReadAsStringAsync(Cancellation));
        Assert.Equal((head, "default"), (mergeAsked.Sha, mergeAsked.MergeAction));
        Assert.StartsWith("Accepted at 7a11000: Sofa merges", merging.Detail);
        Assert.Equal(("Accepted", head), (done.Validation!.Standing, done.Validation.Accept!.Head));
        Assert.Equal((await sofa.SetUp).FirstUser.Id, done.Validation.Accept.ByUserId);
        Assert.Contains($"{(await sofa.SetUp).FirstUser.Name} accepted VALG-1 at 7a11000, so Sofa merges it into the main branch.", acceptedReport.Body);
        Assert.Contains($"is merged, so VALG-1 is done, Accepted by {(await sofa.SetUp).FirstUser.Name}.", mergedReport.Body);
        Assert.EndsWith($"Closes #{issue}", sofa.GitHub.PullRequests[(Valid, pullRequest)].Body);
        Assert.DoesNotContain(inboxAfterwards, i => i.WorkItemKey == "VALG-1");
        Assert.DoesNotContain(sofa.GitHub.RefChanges, c => c.Repository == Valid && c.Ref == "refs/heads/main");
    }

    [Fact]
    public async Task A_Request_labelled_sofa_autonomous_merges_as_its_Flow_ends_and_waits_Unverified_until_a_User_Accepts_it()
    {
        const long issue = 1011;
        const long pullRequest = 1012;
        const string head = "7a12000000000000000000000000000000000001";
        var (val, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Val, "Val's key");
        var project = await _flows.ProjectAsync("VALA", "sofa-vala", new() { ["Triage"] = Small });
        await LabelledAsync(issue, "sofa-vala", FakeGitHub.Val, ["sofa:autonomous", "sofa-vala"]);
        await PullRequestOpenedAsync(val, project, "VALA-1", pullRequest, head);

        var mergeAsked = await sofa.GitHub.MergeAskedAsync(Valid, pullRequest);
        sofa.GitHub.Merge(Valid, pullRequest);
        var unverified = await _flows.WorkItemUntilAsync(val, project, "VALA-1", w => w is { State: "Done", Validation.Standing: "Unverified" });
        var validate = await _flows.InboxUntilAsync(val, items => items.FirstOrDefault(i => i.Kind == "Validation" && i.WorkItemKey == "VALA-1"));
        using var accepted = await _flows.DecideAsync(val, project, "VALA-1", "validation/accept", new { head });
        var acceptedAfterwards = await _flows.WorkItemUntilAsync(val, project, "VALA-1", w => w.Validation?.Standing == "Accepted");
        var mergedReport = await _flows.ReportOnAsync(issue, "Merged");

        Assert.Equal(head, mergeAsked.Sha);
        Assert.Equal(("Autonomous", true), (unverified.Validation!.Mode, unverified.Validation.ModeChosenForTheRequest));
        Assert.Equal("Validate VALA-1: it merged into the main branch Unverified, under Autonomous. Accept it, or file a Correction.", validate.Detail);
        Assert.True(accepted.IsSuccessStatusCode, await accepted.Content.ReadAsStringAsync(Cancellation));
        Assert.Null(acceptedAfterwards.Waiting);
        Assert.Contains("Unverified: it waits for a User to validate it in Sofa", mergedReport.Body);
    }

    [Fact]
    public async Task An_Accept_voided_by_a_head_moved_before_its_merge_sends_the_root_back_to_Showcase_and_Validation_is_asked_again()
    {
        const long issue = 1021;
        const long pullRequest = 1022;
        const string head = "7a13000000000000000000000000000000000001";
        const string movedHead = "7a14000000000000000000000000000000000002";
        var (wim, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Wim, "Wim's key");
        var project = await _flows.ProjectAsync("VALM", "sofa-valm", new() { ["Triage"] = Small }, previewEnvironment: "preview");
        sofa.GitHub.Deployments.Deploy(Valid, head, "success", "https://7a13.sofa-valid.pages.dev");
        await LabelledAsync(issue, "sofa-valm", FakeGitHub.Wim);
        await PullRequestOpenedAsync(wim, project, "VALM-1", pullRequest, head);
        await _flows.WorkItemUntilAsync(wim, project, "VALM-1", w => w.State == "AwaitsValidation");
        using var accepted = await _flows.DecideAsync(wim, project, "VALM-1", "validation/accept", new { head });
        await sofa.GitHub.MergeAskedAsync(Valid, pullRequest);

        sofa.GitHub.PullRequests[(Valid, pullRequest)] = sofa.GitHub.PullRequests[(Valid, pullRequest)] with { HeadSha = movedHead };
        await GitHubWebhooks.PullRequestAsync(sofa, Valid, pullRequest, "synchronize", "VALM-1: Add a theme switch", "sofa/VALM-1", headSha: movedHead);
        var backInShowcase = await _flows.WorkItemUntilAsync(wim, project, "VALM-1", w => w is { Phase: "Showcase", State: "AwaitsPreview" });
        await GitHubWebhooks.DeploymentStatusAsync(sofa, sofa.GitHub.Deployments.Deploy(Valid, movedHead, "success", "https://7a14.sofa-valid.pages.dev"));
        var askedAgain = await _flows.WorkItemUntilAsync(wim, project, "VALM-1", w => w is { State: "AwaitsValidation", Validation.Head: movedHead });
        var validate = await _flows.InboxUntilAsync(wim, items => items.FirstOrDefault(i => i.Kind == "Validation" && i.WorkItemKey == "VALM-1"));
        using var acceptedAtTheOldHead = await _flows.DecideAsync(wim, project, "VALM-1", "validation/accept", new { head });

        Assert.True(accepted.IsSuccessStatusCode, await accepted.Content.ReadAsStringAsync(Cancellation));
        Assert.Null(backInShowcase.Validation!.Accept);
        Assert.Equal(movedHead, askedAgain.Guide!.Commit);
        Assert.Contains("what changed at 7a14000", validate.Detail);
        Assert.False(acceptedAtTheOldHead.IsSuccessStatusCode);
        Assert.Contains("VALM-1 waits for Validation at 7a14000, not 7a13000: look at it again.", await acceptedAtTheOldHead.Content.ReadAsStringAsync(Cancellation));
    }

    [Fact]
    public async Task A_Users_merge_on_GitHub_of_a_root_awaiting_its_Accept_finishes_it_Accepted_by_the_User_linked_to_their_account()
    {
        const long issue = 1031;
        const long pullRequest = 1032;
        const string head = "7a15000000000000000000000000000000000001";
        var (xia, xiaId) = await _flows.UserWithARunnerAsync(FakeGitHub.Xia, "Xia's key");
        var project = await _flows.ProjectAsync("VALH", "sofa-valh", new() { ["Triage"] = Small });
        await LabelledAsync(issue, "sofa-valh", FakeGitHub.Xia);
        await PullRequestOpenedAsync(xia, project, "VALH-1", pullRequest, head);
        await _flows.WorkItemUntilAsync(xia, project, "VALH-1", w => w.State == "AwaitsValidation");

        await GitHubWebhooks.PullRequestAsync(sofa, Valid, pullRequest, "closed", "VALH-1: Add a theme switch", "sofa/VALH-1", merged: true, headSha: head,
            mergedBy: FakeGitHub.Xia);
        var done = await _flows.WorkItemUntilAsync(xia, project, "VALH-1", w => w.State == "Done");
        var mergedReport = await _flows.ReportOnAsync(issue, "Merged");
        var inbox = await _flows.InboxAsync(xia);

        Assert.Equal(("Accepted", xiaId, "xia-gh"), (done.Validation!.Standing, done.Validation.Accept!.ByUserId, done.Validation.Accept.ByGitHubLogin));
        Assert.Contains("Accepted by Xia.", mergedReport.Body);
        Assert.DoesNotContain(inbox, i => i.WorkItemKey == "VALH-1");
    }

    private async Task LabelledAsync(long issue, string label, GitHubAccountOnFake by, string[]? labels = null)
    {
        sofa.GitHub.Write(Valid, issue, "Add a theme switch", "A switch between light and dark.");
        await GitHubWebhooks.LabeledAsync(sofa, Valid, issue, "Add a theme switch", label, by, labels);
    }

    private async Task PullRequestOpenedAsync(WebClientSignIn user, JsonElement project, string key, long number, string head)
    {
        await _flows.WorkItemUntilAsync(user, project, key, w => w.Phase is "Implement" or "Review");
        sofa.GitHub.PullRequests[(Valid, number)] = new PullRequestOnFake($"{key}: Add a theme switch", $"sofa/{key}", false, false, "main",
            HeadSha: head, Number: number, Url: $"https://github.com/{Valid}/pull/{number}", Body: "Adds a theme switch.");
        await GitHubWebhooks.PullRequestAsync(sofa, Valid, number, "opened", $"{key}: Add a theme switch", $"sofa/{key}", headSha: head);
    }
}
