using System.Text.Json;
using Sofa.Contracts;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public class CorrectionTests(SofaApp sofa)
{
    private const string Fixes = "acme/fixes";
    private const string RememberIt = "The switch should remember the choice after a reload.";

    private readonly TestFlows _flows = new(sofa, Fixes);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Correction_filed_from_the_guide_is_a_labelled_issue_delegated_by_its_User_whose_root_is_Blocked_by_the_Request_it_corrects()
    {
        const long issue = 2201;
        const long pullRequest = 2202;
        var head = new string('3', 39) + "a";
        var (ari, ariId) = await _flows.UserWithARunnerAsync(FakeGitHub.Ari, "Ari's key");
        var project = await _flows.ProjectAsync("CORR", "sofa-corr", new() { ["Triage"] = "STUB: outcome small" }, previewEnvironment: "preview");
        sofa.GitHub.Deployments.Deploy(Fixes, head, "success", "https://3333.sofa-fixes.pages.dev");
        sofa.GitHub.PushBranch(Fixes, "sofa/CORR-1", head);
        sofa.GitHub.Write(Fixes, issue, "Add a theme switch", "A switch between light and dark.");
        await GitHubWebhooks.LabeledAsync(sofa, Fixes, issue, "Add a theme switch", "sofa-corr", FakeGitHub.Ari);
        await _flows.WorkItemUntilAsync(ari, project, "CORR-1", w => w.Phase is "Implement" or "Review");
        sofa.GitHub.PullRequests[(Fixes, pullRequest)] = new PullRequestOnFake("CORR-1: Add a theme switch", "sofa/CORR-1", false, false, "main",
            HeadSha: head, Number: pullRequest, Url: $"https://github.com/{Fixes}/pull/{pullRequest}", Body: "Adds a theme switch.");
        await GitHubWebhooks.PullRequestAsync(sofa, Fixes, pullRequest, "opened", "CORR-1: Add a theme switch", "sofa/CORR-1", headSha: head);
        var guided = await _flows.WorkItemUntilAsync(ari, project, "CORR-1", w => w is { State: "AwaitsValidation", Guide: not null });

        using var filing = await _flows.DecideAsync(ari, project, "CORR-1", "corrections", new { whatToChange = RememberIt, failedChecks = new[] { 2 } });
        var filed = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.FiledIssues.Values.SingleOrDefault(i => i.Title.StartsWith("Correction of CORR-1", StringComparison.Ordinal))));
        var labelled = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.IssueChanges.FirstOrDefault(c => c.Repository == Fixes && c.Number == filed.Number && c.Change == "+sofa-corr")));
        var correction = await _flows.WorkItemUntilAsync(ari, project, "CORR-2", w => w.Blocks?.BlockedBy.Count == 1);
        var takenInOnce = ServiceLogs.LoggedAsync(sofa, SofaServices.Flow, line => line.Contains("Flow already has a Work Item for Request", StringComparison.Ordinal));
        await GitHubWebhooks.LabeledAsync(sofa, Fixes, filed.Number, filed.Title, "sofa-corr", FakeGitHub.Ari);
        await takenInOnce;
        var corrected = await _flows.WorkItemUntilAsync(ari, project, "CORR-1", w => w.Blocks?.Blocking.Count == 1);
        var mergedIn = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.BranchMerges.SingleOrDefault(m => m.Into == "sofa/CORR-2")));
        var building = await _flows.WorkItemUntilAsync(ari, project, "CORR-2", w => w.Phase is "Implement" or "Review");

        Assert.True(filing.IsSuccessStatusCode, await filing.Content.ReadAsStringAsync(Cancellation));
        Assert.Equal("The stub's second criterion is met.", guided.Guide!.Checks[1].Criterion);
        Assert.Equal($"Correction of CORR-1: {RememberIt}", filed.Title);
        Assert.StartsWith(RememberIt, filed.Body);
        Assert.Contains("- The stub's second criterion is met.", filed.Body);
        Assert.DoesNotContain("first criterion", filed.Body);
        Assert.Contains($"A Correction of https://github.com/{Fixes}/issues/{issue}, CORR-1", filed.Body);
        Assert.Empty(filed.Labels);
        Assert.Equal("+sofa-corr", labelled.Change);
        Assert.Equal(ariId, correction.DelegatingUserId);
        Assert.Equal(new Block("CORR-1", "Add a theme switch", "AwaitsValidation", "Validate", true), Assert.Single(correction.Blocks!.BlockedBy));
        Assert.Equal(("AwaitsValidation", "Validate"), (corrected.State, corrected.Phase));
        Assert.Equal(("CORR-2", true), (Assert.Single(corrected.Blocks!.Blocking).Key, corrected.Blocks.Blocking[0].OfACorrection));
        Assert.Equal("sofa/CORR-1", mergedIn.Branch);
        Assert.Equal(ariId, building.DelegatingUserId);
    }
}
