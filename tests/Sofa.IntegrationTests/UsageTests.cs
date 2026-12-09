using System.Net;

namespace Sofa.IntegrationTests;

public class UsageTests(SofaApp sofa)
{
    private readonly TestRuns _runs = new(sofa);
    private readonly TestUsage _usage = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Runs_figures_are_added_up_on_the_day_it_ended_by_its_Runner_Agent_and_Project_and_another_period_leaves_them_out()
    {
        var (ott, ottId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Ott);
        var runner = await _runs.AddRunnerAsync(ott, "api-key", new { name = "Ott's key", apiKey = "sk-ant-api03-ott", forTheTeam = false });
        var project = await sofa.TheProjectForRuns;

        var run = await _runs.UntilAsync(ott, await _runs.StartAsync(ottId, "Spec"), r => r is { State: "Finished", Figures: not null });
        var day = TestUsage.DayOf(run.EndedAt!.Value);
        var byRunner = await _usage.UntilAsync(ott, day, "Runner", usage => usage.Rows.Any(row => row.Id == runner.Id));
        var byAgent = await _usage.ReadAsync(ott, day, day, "Agent");
        var byProject = await _usage.ReadAsync(ott, day, day, "Project");
        var dayBefore = await _usage.ReadAsync(ott, day.AddDays(-1), day.AddDays(-1), "Runner");

        var ottsKey = byRunner.Rows.Single(row => row.Id == runner.Id);
        Assert.Equal(("Ott's key", new TestUsage.Figures(1, 0, 4200, 12, 345, 6789, 1011, StubWorker.CostOfARun, 0, 0)), (ottsKey.Name, ottsKey.Figures));
        Assert.Equal((day, day, "Runner"), (byRunner.From, byRunner.To, byRunner.By));
        Assert.Equal(byRunner.Rows.Sum(row => row.Figures.Cost), byRunner.Total.Cost);
        Assert.Contains(byAgent.Rows,
            row => row.Id == run.AgentId && row.Name == $"{project.Agents.Single(agent => agent.Id == run.AgentId).Name} · {project.Key}" && row.Figures.Runs >= 1);
        Assert.Contains(byProject.Rows, row => row.Name == project.Key && row.Figures.Runs >= 1);
        Assert.DoesNotContain(dayBefore.Rows, row => row.Id == runner.Id);
    }

    [Fact]
    public async Task A_Run_stopped_before_Claude_Codes_result_is_counted_as_a_Run_with_no_figures()
    {
        var (sky, skyId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Sky);
        var runner = await _runs.AddRunnerAsync(sky, "api-key", new { name = "Sky's key", apiKey = "sk-ant-api03-sky", forTheTeam = false });
        var runId = await _runs.StartAsync(skyId, "Triage", "STUB: hang");
        await _runs.RunningContainerAsync(sky, runId);

        using var stopping = await sky.PostAsJsonAsync($"{await _runs.WorkspaceApiAsync()}/runs/{runId}/stop", null, Cancellation);
        var stopped = await _runs.UntilAsync(sky, runId, r => r.State == "Stopped");
        var usage = await _usage.UntilAsync(sky, TestUsage.DayOf(stopped.EndedAt!.Value), "Runner", u => u.Rows.Any(row => row.Id == runner.Id));

        Assert.Equal(HttpStatusCode.OK, stopping.StatusCode);
        Assert.Equal(new TestUsage.Figures(1, 1, 0, 0, 0, 0, 0, 0, 0, 0), usage.Rows.Single(row => row.Id == runner.Id).Figures);
    }

    [Fact]
    public async Task A_team_Runners_Usage_is_seen_by_its_Teams_Users_and_the_Admins_and_a_personal_Runners_by_its_owner_and_the_Admins()
    {
        var team = (await sofa.SetUp).FirstUser.TeamId;
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        await _runs.AddRunnerAsync(ada, "api-key", new { name = "Usage's team key", apiKey = "sk-ant-api03-usage-team", forTheTeam = true });
        var (pru, pruId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Pru);
        var (rio, rioId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Rio);
        var riosKey = await _runs.AddRunnerAsync(rio, "api-key", new { name = "Rio's key", apiKey = "sk-ant-api03-rio", forTheTeam = false });

        var onATeamRunner = await _runs.UntilAsync(pru, await _runs.StartAsync(pruId, "Triage"), r => r is { State: "Finished", Figures: not null });
        var onRiosKey = await _runs.UntilAsync(rio, await _runs.StartAsync(rioId, "Triage"), r => r is { State: "Finished", Figures: not null });
        using var rioLeavesTheTeam = await ada.SendAsync(HttpMethod.Delete, $"{await _runs.WorkspaceApiAsync()}/teams/{team}/users/{rioId}", null, Cancellation);
        var day = TestUsage.DayOf(onRiosKey.EndedAt!.Value);
        var seenByAda = await _usage.UntilAsync(ada, day, "Runner",
            usage => usage.Rows.Any(row => row.Id == onATeamRunner.RunnerId) && usage.Rows.Any(row => row.Id == riosKey.Id));
        var seenByPru = await _usage.ReadAsync(pru, day, day, "Runner");
        var seenByRio = await _usage.ReadAsync(rio, day, day, "Runner");
        var byTeamForAda = await _usage.ReadAsync(ada, day, day, "Team");
        using var byTeamForPru = await _usage.AskAsync(pru, day, day, "Team");

        Assert.Equal(HttpStatusCode.NoContent, rioLeavesTheTeam.StatusCode);
        Assert.Equal(TestUsage.DayOf(onATeamRunner.EndedAt!.Value), day);
        Assert.Contains(seenByPru.Rows, row => row.Id == onATeamRunner.RunnerId);
        Assert.DoesNotContain(seenByPru.Rows, row => row.Id == riosKey.Id);
        Assert.Contains(seenByRio.Rows, row => row.Id == riosKey.Id);
        Assert.DoesNotContain(seenByRio.Rows, row => row.Id == onATeamRunner.RunnerId);
        Assert.Contains(seenByAda.Rows, row => row.Id == riosKey.Id && row.Name == "Rio's key");
        Assert.Contains(byTeamForAda.Rows, row => row.Id == team && row.Figures.Runs >= 1);
        Assert.Contains(byTeamForAda.Rows, row => row.Id == null && row.Name == "Personal Runners" && row.Figures.Runs >= 1);
        Assert.Equal(HttpStatusCode.Forbidden, byTeamForPru.StatusCode);
    }

    [Fact]
    public async Task Runs_ending_together_are_each_counted_though_they_add_to_the_same_vendor_and_model()
    {
        const int Together = 8;
        var (fia, fiaId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Fia);
        var runner = await _runs.AddRunnerAsync(fia, "api-key", new { name = "Fia's key", apiKey = "sk-ant-api03-fia", runsAtOnce = Together, forTheTeam = false });

        var started = await Task.WhenAll(Enumerable.Range(0, Together).Select(_ => _runs.StartAsync(fiaId, "Triage")));
        var ended = await Task.WhenAll(started.Select(runId => _runs.UntilAsync(fia, runId, r => r is { State: "Finished", Figures: not null })));
        var usage = await _usage.UntilAsync(fia, TestUsage.DayOf(ended.Max(run => run.EndedAt!.Value)), "Runner",
            u => u.Rows.SingleOrDefault(row => row.Id == runner.Id)?.Figures.Runs == Together);

        Assert.Equal(Together * StubWorker.CostOfARun, usage.Rows.Single(row => row.Id == runner.Id).Figures.Cost);
    }

    [Fact]
    public async Task A_period_ending_before_it_starts_is_refused()
    {
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        using var asked = await _usage.AskAsync(ada, today, today.AddDays(-1), "Project");

        Assert.Equal(HttpStatusCode.BadRequest, asked.StatusCode);
    }
}
