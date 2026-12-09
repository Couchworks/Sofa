using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;
using Sofa.Execution.Runs;

namespace Sofa.UnitTests.Execution.Runs;

public class RunTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 27, 12, 0, 0, TimeSpan.Zero);

    public static readonly MappedModel Haiku = new(Vendor.Anthropic, Level.Easy, "haiku", ReasoningEffort: null);

    public static Run Waiting(
        int retryLimit = 2,
        Priority priority = Priority.None,
        DateTimeOffset? queuedAt = null,
        Guid? delegatingUserId = null,
        Guid? workspaceId = null,
        Vendor? pinnedVendor = null,
        IReadOnlyList<Vendor>? vendorOrder = null) =>
        Run.From(new StartRun(
            Guid.NewGuid(), workspaceId ?? Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), PhaseName.Triage, Guid.NewGuid(), Level.Easy, pinnedVendor,
            vendorOrder ?? [Vendor.Anthropic, Vendor.OpenAI], Sandbox.ReadOnly, delegatingUserId ?? Guid.NewGuid(), priority, "Write a haiku.", retryLimit),
            queuedAt ?? Now);

    private static Run Running(int retryLimit = 2)
    {
        var run = Waiting(retryLimit);
        run.StartOn(Guid.NewGuid(), Haiku, Now);
        return run;
    }

    [Fact]
    public void A_Run_finishes_only_while_it_runs()
    {
        var waiting = Waiting();
        var running = Running();

        Assert.False(waiting.Finish("small", Now));
        Assert.True(running.Finish("small", Now));
        Assert.Equal((RunState.Finished, "small"), (running.State, running.Outcome));
        Assert.False(running.Fail("too late", Now));
        Assert.Equal(RunState.Finished, running.State);
    }

    [Fact]
    public void A_Run_ends_with_a_Question_only_while_it_runs_and_says_so_when_it_ends()
    {
        var running = Running();
        var questionId = Guid.NewGuid();

        Assert.False(Waiting().EndWithQuestion(questionId, "Follow the system?", Now));
        Assert.True(running.EndWithQuestion(questionId, "Follow the system?", Now));
        Assert.False(running.Finish("small", Now));
        Assert.Equal((RunState.Finished, null, new AskedQuestion(questionId, "Follow the system?")),
            (running.State, running.Outcome, running.Asked));
        Assert.Equal(new AskedQuestion(questionId, "Follow the system?"), running.Ended.Question);
        Assert.Equal(new AskedQuestion(questionId, "Follow the system?"), running.Details.Question);
    }

    [Fact]
    public void A_finished_Run_says_its_Outcome_and_Phase_when_it_ends()
    {
        var running = Running();
        running.Finish("full", Now);

        Assert.Equal((PhaseName.Triage, "full", (AskedQuestion?)null), (running.Ended.Phase, running.Ended.Outcome, running.Ended.Question));
        Assert.Equal("full", running.Details.Outcome);
    }

    [Fact]
    public void A_failed_Run_with_retries_left_is_retried_as_a_new_Run_with_one_fewer()
    {
        var failed = Running(retryLimit: 2);
        failed.Fail("killed", Now);

        var retry = failed.RetryOnItsOwn(Guid.NewGuid(), Now)!;

        Assert.Equal((RunState.Waiting, 2, 1, failed.Id), (retry.State, retry.Attempt, retry.RetriesLeft, retry.RetryOf));
        Assert.Equal((retry.Id, false), (failed.RetriedBy, failed.WaitsForRetry));
        Assert.Equal((failed.Brief, failed.AgentId, failed.Level, failed.WorkItemId), (retry.Brief, retry.AgentId, retry.Level, retry.WorkItemId));
        Assert.Null(failed.RetryOnItsOwn(Guid.NewGuid(), Now));
    }

    [Fact]
    public void A_lost_Run_is_retried_like_a_failed_one()
    {
        var lost = Running(retryLimit: 1);
        lost.Lose("Execution restarted", Now);

        Assert.NotNull(lost.RetryOnItsOwn(Guid.NewGuid(), Now));
    }

    [Fact]
    public void A_failed_Run_past_its_limit_waits_for_a_Users_Retry_which_starts_afresh()
    {
        var failed = Running(retryLimit: 0);
        failed.Fail("killed", Now);

        Assert.True(failed.WaitsForRetry);
        Assert.Null(failed.RetryOnItsOwn(Guid.NewGuid(), Now));
        var retry = failed.RetryForAUser(Guid.NewGuid(), Now)!;
        Assert.Equal((2, failed.RetryLimit), (retry.Attempt, retry.RetriesLeft));
        Assert.False(failed.WaitsForRetry);
        Assert.Null(failed.RetryForAUser(Guid.NewGuid(), Now));
    }

    [Fact]
    public void A_refused_Run_is_never_retried_on_its_own_but_a_User_may_retry_it()
    {
        var refused = Running();
        refused.Refuse(RefusedAs.SignInAgain, "Sign in again", Now);

        Assert.Equal((RunState.Refused, RefusedAs.SignInAgain, true), (refused.State, refused.RefusedAs, refused.WaitsForRetry));
        Assert.Null(refused.RetryOnItsOwn(Guid.NewGuid(), Now));
        Assert.NotNull(refused.RetryForAUser(Guid.NewGuid(), Now));
    }

    [Fact]
    public void A_stopped_Run_is_retried_only_by_a_User_and_a_finished_one_not_at_all()
    {
        var stopped = Waiting();
        stopped.Stop("Stopped by a User.", Now);
        var finished = Running();
        finished.Finish("done", Now);

        Assert.Null(stopped.RetryOnItsOwn(Guid.NewGuid(), Now));
        Assert.NotNull(stopped.RetryForAUser(Guid.NewGuid(), Now));
        Assert.Null(stopped.RetryForAUser(Guid.NewGuid(), Now));
        Assert.Null(finished.RetryForAUser(Guid.NewGuid(), Now));
        Assert.False(stopped.Stop("again", Now));
    }

    [Fact]
    public void A_waiting_Run_says_why_and_forgets_it_once_it_starts()
    {
        var run = Waiting();

        Assert.True(run.WaitBecause("no Runner"));
        Assert.False(run.WaitBecause("no Runner"));
        Assert.True(run.StartOn(Guid.NewGuid(), Haiku, Now));
        Assert.Null(run.Why);
        Assert.False(run.StartOn(Guid.NewGuid(), Haiku, Now));
    }

    [Fact]
    public void A_Run_keeps_the_vendor_model_and_effort_it_started_with_and_shows_them_beside_its_Level()
    {
        var run = Waiting(pinnedVendor: Vendor.OpenAI);
        var mapped = new MappedModel(Vendor.OpenAI, Level.Easy, "gpt-6.1-terra", ReasoningEffort.Low);

        run.StartOn(Guid.NewGuid(), mapped, Now);

        Assert.Equal((Level.Easy, Vendor.OpenAI, Vendor.OpenAI, "gpt-6.1-terra", ReasoningEffort.Low),
            (run.Details.Level, run.Details.PinnedVendor, run.Details.Vendor, run.Details.Model, run.Details.ReasoningEffort));
    }

    [Fact]
    public void A_waiting_Run_names_no_vendor_or_model_yet()
    {
        var run = Waiting();

        Assert.Equal((null, null), (run.Details.Vendor, run.Details.Model));
    }

    [Fact]
    public void A_retry_keeps_the_Level_pin_and_order_and_takes_its_model_again_when_it_starts()
    {
        var run = Waiting(pinnedVendor: Vendor.OpenAI, vendorOrder: [Vendor.OpenAI, Vendor.Anthropic]);
        run.StartOn(Guid.NewGuid(), new MappedModel(Vendor.OpenAI, Level.Easy, "gpt-6.1-terra", ReasoningEffort.Low), Now);
        run.Fail("lost its container", Now);

        var retry = run.RetryOnItsOwn(Guid.NewGuid(), Now)!;

        Assert.Equal((Level.Easy, Vendor.OpenAI, null, null), (retry.Level, retry.PinnedVendor, retry.Vendor, retry.Model));
        Assert.Equal([Vendor.OpenAI, Vendor.Anthropic], retry.VendorOrder);
    }

    [Fact]
    public void A_Run_names_the_Run_retrying_it_and_the_vendor_and_model_it_ran_on_when_it_ends()
    {
        var failed = Running();
        failed.Fail("killed", Now);
        var retry = failed.RetryOnItsOwn(Guid.NewGuid(), Now)!;

        Assert.Equal(new RunEnded(failed.Id, failed.WorkspaceId, failed.WorkItemId, PhaseName.Triage, RunState.Failed, "killed", null, retry.Id, null, null, null,
            ProjectId: failed.ProjectId, AgentId: failed.AgentId, RunnerId: failed.RunnerId, EndedAt: Now, Vendor: Vendor.Anthropic, Model: "haiku"), failed.Ended);
    }

    [Fact]
    public void A_Run_ended_names_the_Agent_and_the_Runner_it_ran_on_and_when_it_ended_and_one_stopped_while_waiting_no_Runner()
    {
        var runnerId = Guid.NewGuid();
        var ran = Waiting();
        ran.StartOn(runnerId, Haiku, Now);
        ran.Stop("Stopped by a User", Now.AddMinutes(3));
        var neverRan = Waiting();
        neverRan.Stop("Stopped by a User", Now);

        Assert.Equal((ran.AgentId, runnerId, Now.AddMinutes(3)), (ran.Ended.AgentId!.Value, ran.Ended.RunnerId!.Value, ran.Ended.EndedAt!.Value));
        Assert.Null(neverRan.Ended.RunnerId);
    }

    [Theory]
    [InlineData("", 2)]
    [InlineData("Write a haiku.", -1)]
    [InlineData("Write a haiku.", RunLimits.MostRetries + 1)]
    public void A_Run_with_no_Brief_or_a_retry_limit_out_of_range_is_not_queued(string brief, int retryLimit)
    {
        var start = new StartRun(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), PhaseName.Triage, Guid.NewGuid(),
            Level.Easy, null, [Vendor.Anthropic], Sandbox.ReadOnly, Guid.NewGuid(), Priority.None, brief, retryLimit);

        Assert.NotNull(RunRules.ProblemWith(start));
    }

    [Fact]
    public void A_Run_and_its_retry_keep_the_package_hosts_its_Project_listed()
    {
        var run = Run.From(new StartRun(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), PhaseName.Implement, Guid.NewGuid(), Level.Easy, null, [Vendor.Anthropic],
            Sandbox.OwnBranch, Guid.NewGuid(), Priority.None, "Build it.", 2, PackageHosts: ["pkgs.example.com"]), Now);
        run.StartOn(Guid.NewGuid(), Haiku, Now);
        run.Fail("lost its container", Now);

        var retry = run.RetryOnItsOwn(Guid.NewGuid(), Now);

        Assert.Equal(["pkgs.example.com"], run.PackageHosts);
        Assert.Equal(["pkgs.example.com"], retry!.PackageHosts);
    }

    [Fact]
    public void A_Run_keeps_the_step_of_the_Pattern_it_was_started_in_and_its_retry_too()
    {
        var comment = Run.From(new StartRun(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), PhaseName.Plan, Guid.NewGuid(), Level.Medium, null, [Vendor.Anthropic],
            Sandbox.ReadOnly, Guid.NewGuid(), Priority.None, "Comment on the plan.", 2, Step: PatternStep.Comment), Now);
        comment.StartOn(Guid.NewGuid(), Haiku, Now);
        comment.Fail("Its container ended.", Now);

        Assert.Equal(PatternStep.Comment, comment.Step);
        Assert.Equal(PatternStep.Comment, comment.RetryOnItsOwn(Guid.NewGuid(), Now)!.Step);
    }

    private static Run RunningIn(PatternStep step, IReadOnlyList<int>? findingsToSettle = null)
    {
        var run = Run.From(new StartRun(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), PhaseName.Review, Guid.NewGuid(), Level.Hard, null, [Vendor.Anthropic],
            Sandbox.ReadOnlyOnItsBranch, Guid.NewGuid(), Priority.None, "Review it.", 2, "DEMO-1", Step: step, FindingsToSettle: findingsToSettle), Now);
        run.StartOn(Guid.NewGuid(), Haiku, Now);
        return run;
    }

    [Fact]
    public void A_Reviewers_Run_says_its_Findings_when_it_ends_and_a_triages_its_settlements()
    {
        var reviewer = RunningIn(PatternStep.Panel);
        var triage = RunningIn(PatternStep.Triage, [1, 2]);
        RaisedFinding finding = new("The filter forgets a null tag", "It throws.", Blocking: true, "src/list.ts", 12, 18);
        SettlementOfAFinding[] settlements = [new(1, "fix", "It crashes."), new(2, "dismiss", "Not so.")];

        reviewer.Finish("reviewed", Now, [finding]);
        triage.Finish("settled", Now, settlements: settlements);

        Assert.Equal([finding], reviewer.Ended.Findings!);
        Assert.Null(reviewer.Ended.Settlements);
        Assert.Equal(settlements, triage.Ended.Settlements!);
    }

    [Fact]
    public void A_triages_retry_settles_the_same_Findings_in_the_same_step()
    {
        var triage = RunningIn(PatternStep.Triage, [4, 5]);
        triage.Fail("Its container ended.", Now);

        var retry = triage.RetryOnItsOwn(Guid.NewGuid(), Now)!;

        Assert.Equal(PatternStep.Triage, retry.Step);
        Assert.Equal([4, 5], retry.FindingsToSettle);
    }

    [Fact]
    public void A_Run_of_a_Project_keeping_Knowledge_says_what_it_proposed_its_Project_and_Work_Item_when_it_ends_and_its_retry_keeps_Knowledge_too()
    {
        var start = new StartRun(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), PhaseName.Spec, Guid.NewGuid(), Level.Hard, null, [Vendor.Anthropic],
            Sandbox.ReadOnly, Guid.NewGuid(), Priority.None, "Write the spec.", 2, "WEB-18", KeepsKnowledge: true);
        var spec = Run.From(start, Now);
        var failing = Run.From(start with { RunId = Guid.NewGuid() }, Now);
        var proposals = new Proposals(Terms: [Contracts.Knowledge.ProposalRulesTests.SavedFilter]);
        spec.StartOn(Guid.NewGuid(), Haiku, Now);
        failing.StartOn(Guid.NewGuid(), Haiku, Now);
        failing.Fail("Its container ended.", Now);

        spec.Finish("specified", Now, proposals: proposals);

        Assert.True(spec.KeepsKnowledge);
        Assert.Equal((start.ProjectId, "WEB-18", proposals), (spec.Ended.ProjectId, spec.Ended.WorkItemKey, spec.Ended.Proposals));
        Assert.True(failing.RetryOnItsOwn(Guid.NewGuid(), Now)!.KeepsKnowledge);
        Assert.Null(failing.Ended.Proposals);
    }

    private static readonly RunFigures Spent = new(12, 90000, 1.25m, AtApiPrices: true, [new ModelTokens("claude-opus-5-5", 10, 2000, 300000, 40000)]);

    [Fact]
    public void A_Run_its_Agent_ends_is_known_to_have_ended_only_once_its_output_ends_keeping_the_figures_of_its_result()
    {
        var finished = Running();
        var asking = Running();

        finished.Finish("small", Now);
        asking.EndWithQuestion(Guid.NewGuid(), "Follow the system?", Now);

        Assert.Equal((true, false), (finished.HasEnded, finished.EndIsKnown));
        Assert.False(asking.EndIsKnown);
        Assert.True(finished.EndOutput(Spent));
        Assert.True(asking.EndOutput(null));
        Assert.Equal((true, Spent), (finished.EndIsKnown, finished.Ended.Figures));
        Assert.Equal(Spent, finished.Details.Figures);
        Assert.Equal((true, (RunFigures?)null), (asking.EndIsKnown, asking.Ended.Figures));
        Assert.False(finished.EndOutput(null));
        Assert.Equal(Spent, finished.Figures);
    }

    [Fact]
    public void A_Run_whose_output_ends_with_a_result_before_it_fails_keeps_the_figures_when_it_fails()
    {
        var crashed = Running();

        Assert.True(crashed.EndOutput(Spent));
        Assert.False(crashed.EndIsKnown);
        crashed.Fail("Its container ended with exit code 1.", Now);

        Assert.Equal((true, Spent), (crashed.EndIsKnown, crashed.Ended.Figures));
    }

    [Fact]
    public void A_Run_that_ended_otherwise_keeps_no_figures_from_a_result_coming_after()
    {
        var stopped = Running();
        var refused = Running();
        stopped.Stop("Stopped by a User.", Now);
        refused.Refuse(RefusedAs.SignInAgain, "Sign in again", Now);

        Assert.True(stopped.EndIsKnown);
        Assert.True(refused.EndIsKnown);
        stopped.EndOutput(Spent);
        refused.EndOutput(Spent);
        Assert.Equal(((RunFigures?)null, (RunFigures?)null), (stopped.Figures, refused.Figures));
    }

    [Fact]
    public void A_Run_its_Agent_ends_after_its_output_ended_is_known_to_have_ended_at_once()
    {
        var running = Running();

        Assert.True(running.EndOutput(null));
        running.Finish("small", Now);

        Assert.True(running.EndIsKnown);
        Assert.Null(running.Ended.Figures);
    }

    [Fact]
    public void A_Showcase_Run_says_how_many_screenshots_its_checks_took_when_it_ends()
    {
        var showcase = Running();
        var checks = new[]
        {
            new ShowcaseCheck("The page turns dark.", "https://preview.example/", ["Open the page."], "dark.png"),
            new ShowcaseCheck("The page turns light.", "https://preview.example/", ["Open the page."], "light.png"),
            new ShowcaseCheck("The page reads aloud.", null, ["Open the page."]),
        };

        showcase.Finish("showcased", Now, checks: checks);

        Assert.Equal(2, showcase.Ended.Screenshots);
        Assert.Equal(0, Running().Ended.Screenshots);
    }
}
