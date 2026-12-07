using System.Globalization;
using Sofa.Contracts.Execution;
using Sofa.Notices.Budgets;
using Sofa.Notices.Inbox;

namespace Sofa.UnitTests.Notices.Budgets;

public class BudgetRulesTests
{
    private static readonly Guid Ada = Guid.NewGuid();
    private static readonly Guid Engines = Guid.NewGuid();
    private static readonly DateOnly December = new(2026, 12, 1);
    private static readonly DateOnly November = new(2026, 11, 1);
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    private static RunnerBudget Budget(decimal monthly, RunnerOwner? owner = null) => new()
    {
        RunnerId = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        RunnerName = "Ada's Max",
        Owner = owner ?? RunnerOwner.User(Ada),
        MonthlyBudget = monthly,
    };

    [Fact]
    public void A_month_is_the_calendar_month_its_day_falls_in()
    {
        Assert.Equal(December, BudgetRules.MonthOf(new DateOnly(2026, 12, 31)));
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), BudgetRules.StartOfTheMonth(Now));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("10.50", true)]
    [InlineData("0.01", true)]
    [InlineData("0", false)]
    [InlineData("-5", false)]
    [InlineData("10.005", false)]
    [InlineData("1000000.01", false)]
    public void A_monthly_budget_is_none_or_whole_cents_above_nothing_up_to_a_million_dollars(string? budget, bool fine)
    {
        Assert.Equal(fine, BudgetRules.ProblemWith(budget is null ? null : decimal.Parse(budget, CultureInfo.InvariantCulture)) is null);
    }

    [Fact]
    public void A_Runner_warns_once_as_it_first_reaches_80_and_once_as_it_first_reaches_100_percent()
    {
        var budget = Budget(10m);

        Assert.Empty(budget.Hear(December, 7.99m));
        Assert.Equal([80], budget.Hear(December, 8m));
        Assert.Empty(budget.Hear(December, 9.5m));
        Assert.Equal([100], budget.Hear(December, 10m));
        Assert.Empty(budget.Hear(December, 14m));
    }

    [Fact]
    public void One_Run_crossing_both_thresholds_at_once_warns_twice()
    {
        Assert.Equal([80, 100], Budget(0.01m).Hear(December, 0.0123m));
    }

    [Fact]
    public void A_new_month_warns_afresh()
    {
        var budget = Budget(10m);
        budget.Hear(November, 12m);

        Assert.Equal([80], budget.Hear(December, 8.5m));
    }

    [Fact]
    public void A_budget_set_on_a_Runner_already_past_80_percent_warns_as_its_next_Run_is_counted()
    {
        Assert.Equal([80], Budget(10m).Hear(December, 9m));
    }

    [Fact]
    public void A_budget_raised_above_what_was_spent_warns_again_at_the_thresholds_it_no_longer_reaches()
    {
        var budget = Budget(10m);
        budget.Hear(December, 10.5m);

        budget.Change(12m, December, 10.5m);
        Assert.Equal([100], budget.Hear(December, 12m));

        budget.Change(20m, December, 12m);
        Assert.Equal([80], budget.Hear(December, 16m));
    }

    [Fact]
    public void A_budget_lowered_under_what_was_spent_warns_as_the_next_Run_is_counted()
    {
        var budget = Budget(10m);
        budget.Hear(December, 8m);

        budget.Change(5m, December, 8m);

        Assert.Equal(5m, budget.MonthlyBudget);
        Assert.Equal([100], budget.Hear(December, 8.2m));
    }

    [Fact]
    public void A_personal_Runners_warning_goes_to_its_owner_naming_it_what_it_spent_and_its_budget()
    {
        var budget = Budget(10m);
        var runId = Guid.NewGuid();

        var warning = BudgetRules.WarningOf(budget, 80, 8.4m, runId, Now);

        Assert.Equal((InboxItemKind.RunnerBudgetNearlySpent, InboxAudience.TheUser, Ada, runId), (warning.Kind, warning.For, warning.UserId, warning.SubjectId));
        Assert.Equal("Ada's Max has spent 80% of its budget", warning.Title);
        Assert.Equal("It has spent ≈ $8.40 of its $10.00 monthly budget in December 2026. Its Runs go on, as a budget only warns.", warning.Detail);
        Assert.Equal((InboxEndpoints.RunnersPage, Now, budget.WorkspaceId), (warning.Url, warning.RaisedAt, warning.WorkspaceId));
    }

    [Fact]
    public void A_team_Runners_warning_goes_to_the_Admins()
    {
        var warning = BudgetRules.WarningOf(Budget(10m, RunnerOwner.Team(Engines)), 100, 10.25m, Guid.NewGuid(), Now);

        Assert.Equal((InboxItemKind.RunnerBudgetSpent, InboxAudience.TheWorkspacesAdmins, (Guid?)null), (warning.Kind, warning.For, warning.UserId));
        Assert.Equal("Ada's Max has spent its budget", warning.Title);
        Assert.StartsWith("It has spent ≈ $10.25 of its $10.00 monthly budget", warning.Detail);
    }

    [Fact]
    public void A_warning_is_shown_in_the_month_it_was_raised_only()
    {
        Assert.True(BudgetRules.IsShown(BudgetRules.WarningOf(Budget(10m), 80, 8m, Guid.NewGuid(), Now), Now.AddDays(24)));
        Assert.False(BudgetRules.IsShown(BudgetRules.WarningOf(Budget(10m), 80, 8m, Guid.NewGuid(), Now), Now.AddDays(25)));
    }
}
