using System.Text.Json;
using Npgsql;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests.Flow;

public sealed class TestIntegrationBranches(SofaApp sofa, string repository = TestProjects.DemoRepository)
{
    public const string TwoChildren = "STUB: child Settings page\nSTUB: child Theme switch";
    public const string IntegratorTakesAWhile = "STUB: take 15s";
    public const string NoCommit = "0000000000000000000000000000000000000000";

    private readonly TestFlows _flows = new(sofa, repository);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async Task SplitAsync(WebClientSignIn user, JsonElement project, long issue, string projectKey, string label, GitHubAccountOnFake by)
    {
        sofa.GitHub.Write(repository, issue, "Add a settings page", "With a theme switch and a font-size choice.");
        await GitHubWebhooks.LabeledAsync(sofa, repository, issue, "Add a settings page", label, by);
        await _flows.WorkItemUntilAsync(user, project, $"{projectKey}-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        await _flows.DecideAsync(user, project, $"{projectKey}-1", "phases/Plan/approval", new { });
        await EventuallyAsync(() => Task.FromResult(
            sofa.GitHub.RefChanges.SingleOrDefault(c => c is { Method: "POST" } && c.Repository == repository && c.Ref == $"refs/heads/sofa/{projectKey}-1")));
        await GitHubWebhooks.PushedAsync(sofa, repository, $"refs/heads/sofa/{projectKey}-1", NoCommit, FakeGitHub.MainHead, FakeGitHub.AppBot,
            created: true);
    }

    public async Task OpenedIntoTheIntegrationBranchAsync(WebClientSignIn user, JsonElement project, long number, string key, string title, string rootKey)
    {
        sofa.GitHub.PullRequests[(repository, number)] = new PullRequestOnFake($"{key}: {title}", $"sofa/{key}", false, false, $"sofa/{rootKey}",
            HeadSha: FakeGitHub.HeadOf(number));
        await GitHubWebhooks.PullRequestAsync(sofa, repository, number, "opened", $"{key}: {title}", $"sofa/{key}", baseBranch: $"sofa/{rootKey}",
            headSha: FakeGitHub.HeadOf(number));
        await _flows.WorkItemUntilAsync(user, project, key, w => w.PullRequest?.State == "Open");
    }

    public async Task MergedBySofaAsync(long number, string key, string title, string rootKey)
    {
        var before = sofa.GitHub.HeadOfBranch(repository, $"sofa/{rootKey}");
        var mergeCommit = sofa.GitHub.Merge(repository, number);
        await GitHubWebhooks.PullRequestAsync(sofa, repository, number, "closed", $"{key}: {title}", $"sofa/{key}", merged: true,
            baseBranch: $"sofa/{rootKey}", headSha: FakeGitHub.HeadOf(number), mergeCommitSha: mergeCommit);
        await GitHubWebhooks.PushedAsync(sofa, repository, $"refs/heads/sofa/{rootKey}", before, mergeCommit, FakeGitHub.AppBot);
    }

    public async Task MergedIntoTheIntegrationBranchAsync(WebClientSignIn user, JsonElement project, long number, string key, string title, string rootKey)
    {
        await OpenedIntoTheIntegrationBranchAsync(user, project, number, key, title, rootKey);
        await sofa.GitHub.MergeAskedAsync(repository, number, Cancellation);
        await MergedBySofaAsync(number, key, title, rootKey);
    }

    public async Task<GrantOfARun> GrantOfAsync(Guid runId) =>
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

    public sealed record GrantOfARun(string OwnBranch, List<string> AlsoPushes);
}
