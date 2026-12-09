using System.Net;
using System.Net.Http.Json;
using Sofa.Contracts.Execution;

namespace Sofa.IntegrationTests;

public class ChatGptPlanTests(SofaApp sofa)
{
    private readonly TestRuns _runs = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Codex_Run_on_a_ChatGPT_plan_checks_the_sign_in_on_its_volume_then_runs_on_it_with_no_forwarder()
    {
        var (aki, akiId) = await _runs.UserOfNoTeamAsync(FakeGitHub.Aki);
        var runner = await _runs.AddRunnerAsync(aki, "subscription", new { name = "Aki's ChatGPT", vendor = "OpenAI" });
        await StubWorker.SignInToChatGptOnTheVolumeAsync(runner.WorkerVolume!, Cancellation);

        var runId = await _runs.StartAsync(akiId, "Triage", "STUB: tell its sign-in");
        var run = await _runs.UntilAsync(aki, runId, r => r.State == "Finished");
        var said = (await _runs.WholeTranscriptAsync(aki, runId)).Select(entry => entry.Text).OfType<string>().ToList();
        var signIn = (await _runs.RunnersSeenByAsync(aki)).Single(r => r.Id == runner.Id).SignIn!;

        Assert.Equal(("OpenAI", runner.Id), (run.Vendor, run.RunnerId));
        Assert.Contains("signed in to ChatGPT in its home: yes, on the built-in provider", said);
        Assert.True(signIn.SignedIn);
        Assert.Equal(StubWorker.ChatGptLastRefreshed + CodexLoginStatus.LastsUnrefreshedFor, signIn.EndsAt);
        Assert.Equal("", (await Docker.RunAsync(["ps", "--all", "--quiet", "--filter", $"name=sofa-forwarder-{runId}"], Cancellation)).Output.Trim());
    }

    [Fact]
    public async Task An_OpenAI_subscription_Runner_runs_one_Run_at_once_so_a_second_waits_for_the_first()
    {
        var (bly, blyId) = await _runs.UserOfNoTeamAsync(FakeGitHub.Bly);
        var runner = await _runs.AddRunnerAsync(bly, "subscription", new { name = "Bly's ChatGPT", vendor = "OpenAI" });
        await StubWorker.SignInToChatGptOnTheVolumeAsync(runner.WorkerVolume!, Cancellation);
        using var raised = await bly.SendAsync(HttpMethod.Put, $"{await _runs.WorkspaceApiAsync()}/runners/{runner.Id}/runs-at-once",
            new { runsAtOnce = 2 }, Cancellation);

        var first = await _runs.StartAsync(blyId, "Triage", "STUB: take 3s");
        await _runs.UntilAsync(bly, first, r => r.State == "Running");
        var second = await _runs.StartAsync(blyId, "Triage", "STUB: take 3s");
        var secondWaiting = await _runs.UntilAsync(bly, second, r => r.State == "Waiting" && r.Why is not null);
        var firstDone = await _runs.UntilAsync(bly, first, r => r.State == "Finished");
        var secondDone = await _runs.UntilAsync(bly, second, r => r.State == "Finished");

        Assert.Equal((1, true), (runner.RunsAtOnce, runner.RunsAtOnceIsFixed));
        Assert.Equal(HttpStatusCode.BadRequest, raised.StatusCode);
        Assert.Contains("refresh token rotates", (await raised.Content.ReadFromJsonAsync<Problem>(Cancellation))!.Title);
        Assert.Contains("Bly's ChatGPT runs 1 at once", secondWaiting.Why);
        Assert.Equal((runner.Id, runner.Id), (firstDone.RunnerId, secondDone.RunnerId));
    }

    [Fact]
    public async Task A_volume_not_signed_in_to_ChatGPT_refuses_its_Run_as_sign_in_again()
    {
        var (cas, casId) = await _runs.UserOfNoTeamAsync(FakeGitHub.Cas);
        var runner = await _runs.AddRunnerAsync(cas, "subscription", new { name = "Cas's ChatGPT", vendor = "OpenAI" });
        StubWorker.WillMake(runner.WorkerVolume!);

        var runId = await _runs.StartAsync(casId, "Triage");
        var refused = await _runs.UntilAsync(cas, runId, r => r.State == "Refused");
        var seen = (await _runs.RunnersSeenByAsync(cas)).Single(r => r.Id == runner.Id).SignIn!;

        Assert.Equal("SignInAgain", refused.RefusedAs);
        Assert.Contains($"sofa runner login {runner.Id}", refused.Why);
        Assert.False(seen.SignedIn);
        Assert.NotNull(seen.CheckedAt);
    }

    private sealed record Problem(string Title);
}
