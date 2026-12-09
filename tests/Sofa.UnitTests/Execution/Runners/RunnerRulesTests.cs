using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Execution.Runners;

namespace Sofa.UnitTests.Execution.Runners;

public class RunnerRulesTests
{
    private static readonly Guid Ada = Guid.NewGuid();
    private static readonly Guid Bea = Guid.NewGuid();
    private static readonly Guid Engines = Guid.NewGuid();

    private static CreateRunner Runner(
        RunnerKind kind, Guid? apiKeyId = null, int runsAtOnce = 2, string name = "Mine", Vendor vendor = Vendor.Anthropic) =>
        new(Guid.NewGuid(), Guid.NewGuid(), name, kind, vendor, Ada, runsAtOnce, apiKeyId);

    [Fact]
    public void A_personal_subscription_Runner_is_fine()
    {
        Assert.Null(RunnerRules.ProblemWith(Runner(RunnerKind.Subscription)));
    }

    [Fact]
    public void An_API_key_Runner_needs_its_key_and_a_subscription_Runner_holds_none()
    {
        Assert.NotNull(RunnerRules.ProblemWith(Runner(RunnerKind.ApiKey)));
        Assert.Null(RunnerRules.ProblemWith(Runner(RunnerKind.ApiKey, Guid.NewGuid())));
        Assert.NotNull(RunnerRules.ProblemWith(Runner(RunnerKind.Subscription, Guid.NewGuid())));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(RunnerLimits.MostRunsAtOnce + 1)]
    public void A_limit_outside_its_range_is_refused(int runsAtOnce)
    {
        Assert.NotNull(RunnerRules.ProblemWith(Runner(RunnerKind.Subscription, runsAtOnce: runsAtOnce)));
    }

    [Fact]
    public void An_OpenAI_subscription_Runner_runs_one_Run_at_once_since_its_sign_ins_refresh_token_rotates()
    {
        Assert.Null(RunnerRules.ProblemWith(Runner(RunnerKind.Subscription, runsAtOnce: 1, vendor: Vendor.OpenAI)));
        Assert.Equal(
            "An OpenAI subscription Runner runs one Run at once: its sign-in's refresh token rotates, and two Runs at once could sign it out.",
            RunnerRules.ProblemWith(Runner(RunnerKind.Subscription, runsAtOnce: 2, vendor: Vendor.OpenAI)));
        Assert.NotNull(RunnerRules.RunsAtOnceProblem(RunnerKind.Subscription, Vendor.OpenAI, 2));
        Assert.Null(RunnerRules.RunsAtOnceProblem(RunnerKind.ApiKey, Vendor.OpenAI, 2));
        Assert.Null(RunnerRules.RunsAtOnceProblem(RunnerKind.Subscription, Vendor.Anthropic, 2));
    }

    [Fact]
    public void Only_an_OpenAI_subscription_Runners_limit_is_fixed_and_a_new_one_starts_at_it()
    {
        Assert.Equal(1, RunnerLimits.FixedRunsAtOnce(RunnerKind.Subscription, Vendor.OpenAI));
        Assert.Null(RunnerLimits.FixedRunsAtOnce(RunnerKind.ApiKey, Vendor.OpenAI));
        Assert.Null(RunnerLimits.FixedRunsAtOnce(RunnerKind.Subscription, Vendor.Anthropic));
        Assert.Equal(1, RunnerLimits.DefaultRunsAtOnceOf(RunnerKind.Subscription, Vendor.OpenAI));
        Assert.Equal(RunnerLimits.DefaultRunsAtOnce, RunnerLimits.DefaultRunsAtOnceOf(RunnerKind.Subscription, Vendor.Anthropic));
    }

    [Fact]
    public void A_Runner_shows_whether_its_limit_is_fixed()
    {
        var chatGpt = new Runner
        {
            Id = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), Name = "Mine", Kind = RunnerKind.Subscription, Vendor = Vendor.OpenAI,
            OwnerUserId = Ada, RunsAtOnce = 1, WorkerVolume = "sofa-worker-x",
        };

        Assert.True(chatGpt.Details.RunsAtOnceIsFixed);
        Assert.False(Stored(RunnerOwner.User(Ada)).Details.RunsAtOnceIsFixed);
    }

    [Fact]
    public void A_Runner_needs_a_name()
    {
        Assert.NotNull(RunnerRules.ProblemWith(Runner(RunnerKind.Subscription, name: " ")));
    }

    [Fact]
    public void A_Worker_volume_is_named_after_its_Runner()
    {
        var runnerId = Guid.NewGuid();

        Assert.Equal($"sofa-worker-{runnerId}", RunnerRules.WorkerVolumeOf(runnerId));
    }

    [Fact]
    public void A_personal_Runner_is_seen_and_changed_by_its_own_User_only()
    {
        var adas = Stored(RunnerOwner.User(Ada));

        Assert.True(RunnerRules.IsSeenBy(adas, Ada, [], isAdmin: false));
        Assert.False(RunnerRules.IsSeenBy(adas, Bea, [Engines], isAdmin: true));
        Assert.Null(adas.Owner.WhyTheyMayNotChange(Ada, isAdmin: false));
        Assert.NotNull(adas.Owner.WhyTheyMayNotChange(Bea, isAdmin: true));
    }

    [Fact]
    public void A_team_Runner_is_seen_by_its_Team_and_the_Admins_and_changed_by_Admins()
    {
        var teams = Stored(RunnerOwner.Team(Engines));

        Assert.True(RunnerRules.IsSeenBy(teams, Bea, [Engines], isAdmin: false));
        Assert.False(RunnerRules.IsSeenBy(teams, Bea, [], isAdmin: false));
        Assert.True(RunnerRules.IsSeenBy(teams, Ada, [], isAdmin: true));
        Assert.NotNull(teams.Owner.WhyTheyMayNotChange(Bea, isAdmin: false));
        Assert.Null(teams.Owner.WhyTheyMayNotChange(Ada, isAdmin: true));
    }

    [Fact]
    public void Only_a_subscription_Runner_shows_its_sign_in()
    {
        var apiKey = Stored(RunnerOwner.Team(Engines));
        var subscription = new Runner
        {
            Id = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), Name = "Mine", Kind = RunnerKind.Subscription, Vendor = Vendor.Anthropic,
            OwnerUserId = Ada, RunsAtOnce = 2, WorkerVolume = "sofa-worker-x", SignedIn = true, SignInEndsAt = DateTimeOffset.UnixEpoch,
        };

        Assert.Null(apiKey.Details.SignIn);
        Assert.True(apiKey.Details.HasApiKey);
        Assert.Equal(new SubscriptionSignIn(true, DateTimeOffset.UnixEpoch, null), subscription.Details.SignIn);
        Assert.False(subscription.Details.HasApiKey);
    }

    private static Runner Stored(RunnerOwner owner) => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        Name = "Runner",
        Kind = RunnerKind.ApiKey,
        Vendor = Vendor.Anthropic,
        OwnerUserId = owner.Kind == RunnerOwnerKind.User ? owner.Id : null,
        OwnerTeamId = owner.Kind == RunnerOwnerKind.Team ? owner.Id : null,
        RunsAtOnce = 2,
        ApiKeyId = Guid.NewGuid(),
    };
}
