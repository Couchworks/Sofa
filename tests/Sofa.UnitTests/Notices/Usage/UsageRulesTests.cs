using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Notices;
using Sofa.Notices.Usage;

namespace Sofa.UnitTests.Notices.Usage;

public class UsageRulesTests
{
    private static readonly Guid WorkspaceId = Guid.NewGuid();
    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly Guid AgentId = Guid.NewGuid();
    private static readonly Guid RunnerId = Guid.NewGuid();
    private static readonly Guid Ada = Guid.NewGuid();
    private static readonly Guid Bea = Guid.NewGuid();
    private static readonly Guid Engines = Guid.NewGuid();
    private static readonly Guid Wheels = Guid.NewGuid();
    private static readonly Guid AdasOwn = Guid.NewGuid();
    private static readonly Guid BeasOwn = Guid.NewGuid();
    private static readonly Guid EnginesKey = Guid.NewGuid();
    private static readonly Guid WheelsKey = Guid.NewGuid();
    private static readonly DateOnly December7 = new(2026, 12, 7);

    private static readonly Dictionary<Guid, RunnerOwner> Owners = new()
    {
        [AdasOwn] = RunnerOwner.User(Ada),
        [BeasOwn] = RunnerOwner.User(Bea),
        [EnginesKey] = RunnerOwner.Team(Engines),
        [WheelsKey] = RunnerOwner.Team(Wheels),
    };
    private static readonly DateTimeOffset HeardAt = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    private static readonly RunFigures TwoModels = new(9, 60_000, 0.45m, AtApiPrices: true,
    [
        new ModelTokens("claude-opus-5-5", 10, 2_000, 300_000, 40_000),
        new ModelTokens("claude-haiku-5-5", 5, 100, 1_000, 0),
    ]);

    private static RunEnded Ended(RunFigures? figures = null, int screenshots = 0, Guid? runnerId = null, DateTimeOffset? endedAt = null, bool started = true) =>
        new(Guid.NewGuid(), WorkspaceId, Guid.NewGuid(), PhaseName.Showcase, figures is null ? RunState.Stopped : RunState.Finished, null, null, null,
            figures is null ? null : "showcased", null, ProjectId: ProjectId, WorkItemKey: "WEB-14", Figures: figures, Screenshots: screenshots,
            AgentId: AgentId, RunnerId: started ? runnerId ?? RunnerId : null, EndedAt: endedAt ?? HeardAt, Vendor: Vendor.Anthropic, Model: "opus");

    private static UsageFigures Figures(int runs = 0, int withoutFigures = 0, decimal cost = 0, int screenshots = 0, int previews = 0) =>
        new(runs, withoutFigures, 0, 0, 0, 0, 0, cost, screenshots, previews);

    private static UsageDay Day(UsageBreakdown by, Guid subjectId, UsageFigures figures, DateOnly? day = null) =>
        new() { Id = Guid.NewGuid(), WorkspaceId = WorkspaceId, Day = day ?? December7, KeptBy = by, SubjectId = subjectId, Figures = figures };

    private static UsageDay Day(UsageBreakdown by, string subjectName, UsageFigures figures) =>
        new() { Id = Guid.NewGuid(), WorkspaceId = WorkspaceId, Day = December7, KeptBy = by, SubjectId = Guid.Empty, SubjectName = subjectName, Figures = figures };

    [Fact]
    public void A_Run_with_figures_counts_one_Run_its_duration_its_tokens_by_kind_over_every_model_its_cost_and_its_screenshots()
    {
        Assert.Equal(new UsageFigures(1, 0, 60_000, 15, 2_100, 301_000, 40_000, 0.45m, 2, 0), UsageRules.FiguresOf(Ended(TwoModels, screenshots: 2)));
    }

    [Fact]
    public void A_Run_ended_with_no_result_counts_as_a_Run_with_no_figures()
    {
        Assert.Equal(new UsageFigures(1, 1, 0, 0, 0, 0, 0, 0, 0, 0), UsageRules.FiguresOf(Ended()));
    }

    [Fact]
    public void A_Run_that_never_started_on_a_Runner_counts_nothing()
    {
        Assert.Null(UsageRules.FiguresOf(Ended(started: false)));
    }

    [Fact]
    public void A_Run_whose_model_has_no_price_counts_its_tokens_and_as_a_Run_without_a_price()
    {
        var unpriced = new RunFigures(4, 30_000, 0, AtApiPrices: false, [new ModelTokens("gpt-6.9-nova", 300, 40, 800, 0)], Unpriced: true);

        Assert.Equal(new UsageFigures(1, 0, 30_000, 300, 40, 800, 0, 0, 0, 0, RunsWithoutPrice: 1), UsageRules.FiguresOf(Ended(unpriced)));
    }

    [Fact]
    public void A_Run_counts_against_its_Project_its_Agent_its_Runner_its_vendor_and_the_model_it_started_on()
    {
        Assert.Equal(
            [
                UsageSubject.Of(UsageBreakdown.Project, ProjectId),
                UsageSubject.Of(UsageBreakdown.Agent, AgentId),
                UsageSubject.Of(UsageBreakdown.Runner, RunnerId),
                UsageSubject.Named(UsageBreakdown.Vendor, "Anthropic"),
                UsageSubject.Named(UsageBreakdown.Model, "opus"),
            ],
            UsageRules.SubjectsOf(Ended(TwoModels)));
    }

    [Fact]
    public void By_vendor_and_by_model_each_row_is_named_by_its_vendor_or_model()
    {
        var days = new[]
        {
            Day(UsageBreakdown.Model, "gpt-6.1-terra", Figures(runs: 2, cost: 0.02m)),
            Day(UsageBreakdown.Model, "opus", Figures(runs: 1, cost: 1.5m)),
            Day(UsageBreakdown.Model, "gpt-6.1-terra", Figures(runs: 1, cost: 0.01m)),
        };

        var report = UsageRules.ReportOf(December7, December7, UsageBreakdown.Model, days, new Dictionary<Guid, RunnerOwner>(), Bea,
            new WorkspaceStanding(IsAdmin: false, []));

        Assert.Equal(
            [new UsageRow(null, Figures(runs: 1, cost: 1.5m), "opus"), new UsageRow(null, Figures(runs: 3, cost: 0.03m), "gpt-6.1-terra")],
            report.Rows);
        Assert.Equal(UsageBreakdown.Vendor, UsageRules.KeptBy(UsageBreakdown.Vendor));
    }

    [Fact]
    public void A_Run_counts_on_the_day_in_UTC_it_ended_or_else_the_day_it_was_heard()
    {
        Assert.Equal(December7, UsageRules.DayOf(Ended(TwoModels, endedAt: new DateTimeOffset(2026, 12, 8, 0, 30, 0, TimeSpan.FromHours(2))), HeardAt));
        Assert.Equal(December7, UsageRules.DayOf(Ended(TwoModels) with { EndedAt = null }, HeardAt));
    }

    [Fact]
    public void Figures_add_up_each_by_each()
    {
        Assert.Equal(new UsageFigures(3, 1, 7, 9, 11, 13, 15, 0.75m, 4, 2, 3),
            UsageRules.Plus(new UsageFigures(1, 0, 3, 4, 5, 6, 7, 0.5m, 1, 0, 1), new UsageFigures(2, 1, 4, 5, 6, 7, 8, 0.25m, 3, 2, 2)));
        Assert.Equal(Figures(previews: 1), UsageRules.OnePreviewOpened);
    }

    [Fact]
    public void A_period_ending_before_it_starts_is_refused()
    {
        Assert.Null(UsageRules.ProblemWith(December7, December7));
        Assert.NotNull(UsageRules.ProblemWith(December7, December7.AddDays(-1)));
    }

    [Fact]
    public void Only_an_Admin_breaks_Usage_down_by_Team_which_is_kept_by_Runner()
    {
        Assert.True(UsageRules.MayBreakDownBy(UsageBreakdown.Team, new WorkspaceStanding(IsAdmin: true, [])));
        Assert.False(UsageRules.MayBreakDownBy(UsageBreakdown.Team, new WorkspaceStanding(IsAdmin: false, [Engines])));
        Assert.True(UsageRules.MayBreakDownBy(UsageBreakdown.Runner, new WorkspaceStanding(IsAdmin: false, [])));
        Assert.Equal(UsageBreakdown.Runner, UsageRules.KeptBy(UsageBreakdown.Team));
        Assert.Equal(UsageBreakdown.Agent, UsageRules.KeptBy(UsageBreakdown.Agent));
    }

    [Fact]
    public void By_Project_each_Projects_days_add_up_into_its_row_the_costliest_first_and_the_total_adds_up_the_rows()
    {
        var web = Guid.NewGuid();
        var dotnet = Guid.NewGuid();
        var days = new[]
        {
            Day(UsageBreakdown.Project, web, Figures(runs: 2, cost: 0.5m, screenshots: 2)),
            Day(UsageBreakdown.Project, dotnet, Figures(runs: 1, cost: 1.25m)),
            Day(UsageBreakdown.Project, web, Figures(runs: 1, withoutFigures: 1, previews: 2), December7.AddDays(1)),
        };

        var report = UsageRules.ReportOf(December7, December7.AddDays(1), UsageBreakdown.Project, days, new Dictionary<Guid, RunnerOwner>(), Bea,
            new WorkspaceStanding(IsAdmin: false, []));

        Assert.Equal(
            [new UsageRow(dotnet, Figures(runs: 1, cost: 1.25m)), new UsageRow(web, Figures(runs: 3, withoutFigures: 1, cost: 0.5m, screenshots: 2, previews: 2))],
            report.Rows);
        Assert.Equal(Figures(runs: 4, withoutFigures: 1, cost: 1.75m, screenshots: 2, previews: 2), report.Total);
        Assert.Equal((December7, December7.AddDays(1), UsageBreakdown.Project), (report.From, report.To, report.By));
    }

    [Fact]
    public void By_Runner_a_User_sees_the_Runners_they_own_and_their_Teams_and_an_Admin_every_Runner()
    {
        var days = Owners.Keys.Select(runner => Day(UsageBreakdown.Runner, runner, Figures(runs: 1, cost: 0.1m))).ToList();

        var seenByBea = UsageRules.ReportOf(December7, December7, UsageBreakdown.Runner, days, Owners, Bea, new WorkspaceStanding(IsAdmin: false, [Engines]));
        var seenByAnAdmin = UsageRules.ReportOf(December7, December7, UsageBreakdown.Runner, days, Owners, Ada, new WorkspaceStanding(IsAdmin: true, []));

        Assert.Equal(new[] { BeasOwn, EnginesKey }.Order(), seenByBea.Rows.Select(row => row.Id!.Value).Order());
        Assert.Equal(Figures(runs: 2, cost: 0.2m), seenByBea.Total);
        Assert.Equal(Owners.Keys.Order(), seenByAnAdmin.Rows.Select(row => row.Id!.Value).Order());
    }

    [Fact]
    public void By_Team_a_team_Runners_days_count_against_its_Team_and_personal_Runners_together_under_none()
    {
        var days = new[]
        {
            Day(UsageBreakdown.Runner, AdasOwn, Figures(runs: 1, cost: 0.25m)),
            Day(UsageBreakdown.Runner, BeasOwn, Figures(runs: 2, cost: 0.25m)),
            Day(UsageBreakdown.Runner, EnginesKey, Figures(runs: 1, cost: 1m)),
        };

        var report = UsageRules.ReportOf(December7, December7, UsageBreakdown.Team, days, Owners, Ada, new WorkspaceStanding(IsAdmin: true, []));

        Assert.Equal([new UsageRow(Engines, Figures(runs: 1, cost: 1m)), new UsageRow(null, Figures(runs: 3, cost: 0.5m))], report.Rows);
    }
}
