using System.Text.Json;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public sealed class TestBlocks(SofaApp sofa, TestFlows flows)
{
    public const string AsksAtPlan = "STUB: ask once Which page should it go on?";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async Task LabelledAsync(WebClientSignIn user, JsonElement project, long issue, string title, string label, GitHubAccountOnFake by, string key)
    {
        sofa.GitHub.Write(flows.Repository, issue, title, $"{title}, please.");
        await GitHubWebhooks.LabeledAsync(sofa, flows.Repository, issue, title, label, by);
        await flows.WorkItemUntilAsync(user, project, key, w => w is { State: "AwaitsAnswer", Phase: "Plan" });
    }

    public async Task AnsweredAsync(WebClientSignIn user, JsonElement project, string key)
    {
        var asking = await flows.WorkItemUntilAsync(user, project, key, w => w.Questions.Any(q => q.Answer is null));
        using var answered = await flows.DecideAsync(user, project, key, $"questions/{asking.Questions.First(q => q.Answer is null).Id}/answer",
            new { answer = "On the settings page." });
        Assert.True(answered.IsSuccessStatusCode, await answered.Content.ReadAsStringAsync(Cancellation));
    }

    public async Task HeadMovedAsync(long number, string key, string head)
    {
        sofa.GitHub.PullRequests[(flows.Repository, number)] = sofa.GitHub.PullRequests[(flows.Repository, number)] with { HeadSha = head };
        await GitHubWebhooks.PullRequestAsync(sofa, flows.Repository, number, "synchronize", $"{key}: Add a theme switch", $"sofa/{key}", headSha: head);
    }

    public async Task<BranchMergeOnFake> MadeOnItsBlockerAsync(string key)
    {
        var merged = await EventuallyAsync(() => Task.FromResult(sofa.GitHub.BranchMerges.SingleOrDefault(m => m.Into == $"sofa/{key}")));
        await GitHubWebhooks.PushedAsync(sofa, flows.Repository, $"refs/heads/sofa/{key}", TestIntegrationBranches.NoCommit, FakeGitHub.MainHead,
            FakeGitHub.AppBot, created: true);
        await GitHubWebhooks.PushedAsync(sofa, flows.Repository, $"refs/heads/sofa/{key}", FakeGitHub.MainHead, merged.Commit!, FakeGitHub.AppBot);
        return merged;
    }
}
