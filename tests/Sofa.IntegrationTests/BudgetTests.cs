using System.Net;
using System.Net.Http.Json;

namespace Sofa.IntegrationTests;

public class BudgetTests(SofaApp sofa)
{
    private const decimal UnderOneRun = 0.01m;

    private readonly TestRuns _runs = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task One_Run_crossing_80_and_100_percent_of_its_Runners_budget_at_once_warns_its_owner_twice_Runs_go_on_and_a_cleared_budget_is_gone()
    {
        var (tia, tiaId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Tia);
        var runner = await _runs.AddRunnerAsync(tia, "api-key", new { name = "Tia's key", apiKey = "sk-ant-api03-tia", forTheTeam = false });
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var setByAnotherUser = await SetBudgetAsync(ada, runner.Id, 50m);
        using var setInPartsOfACent = await SetBudgetAsync(tia, runner.Id, 10.005m);
        using var set = await SetBudgetAsync(tia, runner.Id, UnderOneRun);

        var first = await _runs.UntilAsync(tia, await _runs.StartAsync(tiaId, "Triage"), r => r is { State: "Finished", Figures: not null });
        var warnings = await WarningsUntilAsync(tia, runner.Name, w => w.Count == 2);
        var second = await _runs.UntilAsync(tia, await _runs.StartAsync(tiaId, "Triage"), r => r is { State: "Finished", Figures: not null });
        var budget = await BudgetUntilAsync(tia, runner.Id, b => b.SpentThisMonth == 2 * StubWorker.CostOfARun);
        using var cleared = await SetBudgetAsync(tia, runner.Id, null);

        Assert.Equal(HttpStatusCode.Forbidden, setByAnotherUser.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, setInPartsOfACent.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, set.StatusCode);
        Assert.Equal(["RunnerBudgetNearlySpent", "RunnerBudgetSpent"], warnings.Select(w => w.Kind).Order());
        Assert.All(warnings, w => Assert.Equal((first.Id, "/runners"), (w.SubjectId, w.Url)));
        Assert.Contains(warnings, w => w.Title == "Tia's key has spent 80% of its budget");
        Assert.Contains(warnings, w => w.Title == "Tia's key has spent its budget");
        Assert.All(warnings, w => Assert.StartsWith("It has spent ≈ $0.01 of its $0.01 monthly budget", w.Detail));
        Assert.Equal("Finished", second.State);
        Assert.Equal(UnderOneRun, budget.MonthlyBudget);
        Assert.Equal(2, (await WarningsOfAsync(tia, runner.Name)).Count);
        Assert.Equal(HttpStatusCode.NoContent, cleared.StatusCode);
        Assert.DoesNotContain(await BudgetsOfAsync(tia), b => b.RunnerId == runner.Id);
    }

    [Fact]
    public async Task A_new_month_starts_a_Runners_budget_from_nothing_and_warns_afresh()
    {
        var (ugo, ugoId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Ugo);
        var runner = await _runs.AddRunnerAsync(ugo, "api-key", new { name = "Ugo's key", apiKey = "sk-ant-api03-ugo", forTheTeam = false });
        using var set = await SetBudgetAsync(ugo, runner.Id, UnderOneRun);
        await _runs.UntilAsync(ugo, await _runs.StartAsync(ugoId, "Triage"), r => r is { State: "Finished", Figures: not null });
        await WarningsUntilAsync(ugo, runner.Name, w => w.Count == 2);

        await AsIfItAllHappenedLastMonthAsync(runner.Id, ugoId);
        var beforeTheNewMonthsRun = await BudgetUntilAsync(ugo, runner.Id, _ => true);
        var inTheNewMonth = await _runs.UntilAsync(ugo, await _runs.StartAsync(ugoId, "Triage"), r => r is { State: "Finished", Figures: not null });
        var warnings = await WarningsUntilAsync(ugo, runner.Name, w => w.Count == 2 && w.All(warning => warning.SubjectId == inTheNewMonth.Id));

        Assert.Equal(0m, beforeTheNewMonthsRun.SpentThisMonth);
        Assert.Equal(["RunnerBudgetNearlySpent", "RunnerBudgetSpent"], warnings.Select(w => w.Kind).Order());
    }

    private async Task<HttpResponseMessage> SetBudgetAsync(WebClientSignIn user, Guid runnerId, decimal? monthlyBudget) =>
        await user.SendAsync(HttpMethod.Put, $"{await _runs.WorkspaceApiAsync()}/runners/{runnerId}/budget", new { monthlyBudget }, Cancellation);

    private async Task<List<Budget>> BudgetsOfAsync(WebClientSignIn user)
    {
        using var read = await user.GetWithTokenAsync($"{await _runs.WorkspaceApiAsync()}/runners/budgets", Cancellation);
        read.EnsureSuccessStatusCode();
        return (await read.Content.ReadFromJsonAsync<List<Budget>>(Cancellation))!;
    }

    private Task<Budget> BudgetUntilAsync(WebClientSignIn user, Guid runnerId, Func<Budget, bool> until) =>
        EventuallyAsync(
            async () => (await BudgetsOfAsync(user)).SingleOrDefault(budget => budget.RunnerId == runnerId) is { } budget && until(budget) ? budget : null,
            () => $"Runner {runnerId}'s budget never got there");

    private async Task<List<Warning>> WarningsOfAsync(WebClientSignIn user, string runnerName)
    {
        using var read = await user.GetWithTokenAsync($"{await _runs.WorkspaceApiAsync()}/inbox", Cancellation);
        read.EnsureSuccessStatusCode();
        return [.. (await read.Content.ReadFromJsonAsync<List<Warning>>(Cancellation))!.Where(item => item.Title.StartsWith(runnerName, StringComparison.Ordinal))];
    }

    private Task<List<Warning>> WarningsUntilAsync(WebClientSignIn user, string runnerName, Func<List<Warning>, bool> until) =>
        EventuallyAsync(
            async () => await WarningsOfAsync(user, runnerName) is var warnings && until(warnings) ? warnings : null,
            () => $"{runnerName}'s budget warnings never got there");

    private async Task AsIfItAllHappenedLastMonthAsync(Guid runnerId, Guid ownerId)
    {
        await sofa.Database.ExecuteAsync(
            "update notices.usage_days set day = (day - interval '1 month')::date where kept_by = 'Runner' and subject_id = @runner", ("runner", runnerId));
        await sofa.Database.ExecuteAsync(
            "update notices.runner_budgets set warned_in_month = (warned_in_month - interval '1 month')::date where runner_id = @runner", ("runner", runnerId));
        await sofa.Database.ExecuteAsync(
            "update notices.inbox_items set raised_at = raised_at - interval '1 month' where user_id = @owner and kind like 'RunnerBudget%'", ("owner", ownerId));
    }

    private sealed record Budget(Guid RunnerId, decimal MonthlyBudget, decimal SpentThisMonth);

    private sealed record Warning(string Kind, Guid SubjectId, string Title, string Detail, string Url);
}
