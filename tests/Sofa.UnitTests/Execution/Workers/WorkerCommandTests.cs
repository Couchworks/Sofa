using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Execution.Runners;
using Sofa.Execution.Runs;
using Sofa.Execution.Workers;
using Sofa.UnitTests.Execution.Runs;

namespace Sofa.UnitTests.Execution.Workers;

public class WorkerCommandTests
{
    private const string RunToken = "eyJ.run-token.sig";
    private const string ApiKey = "sk-ant-api03-secret";

    private const string RepositoryTokenValue = "ghs_repository-token";

    private static readonly WorkerOptions Options = new() { Image = "sofa-worker", AgentGatewayAddress = "http://host.docker.internal:5159" };

    private static readonly WorkerPlacement Placement =
        EgressRelay.PlacementBehind("sofa-workers-5159", "172.30.0.2", ["api.anthropic.com", "github.com"], []);

    private static readonly RepositoryToken ReadOnly =
        new(RepositoryTokenValue, DateTimeOffset.UnixEpoch, ["acme/demo"], RepositoryAccess.Read, null);

    private static readonly RepositoryToken PushingItsOwnBranch =
        new(RepositoryTokenValue, DateTimeOffset.UnixEpoch, ["acme/demo", "acme/api"], RepositoryAccess.PushItsOwnBranch, "sofa/DEMO-1");

    private static RunSecrets Secrets(string? apiKey, RepositoryToken? repositories = null) =>
        new(RunToken, apiKey, repositories ?? ReadOnly);

    private static WorkerContainerSpec SpecOf(Run run, Runner runner, RunSecrets secrets)
    {
        run.StartOn(runner.Id, RunTests.Haiku, DateTimeOffset.UnixEpoch);
        return WorkerCommand.For(run, runner, secrets, Placement, Options);
    }

    private static Runner RunnerOf(RunnerKind kind) => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        Name = "Mine",
        Kind = kind,
        Vendor = Vendor.Anthropic,
        OwnerUserId = Guid.NewGuid(),
        RunsAtOnce = 1,
        ApiKeyId = kind == RunnerKind.ApiKey ? Guid.NewGuid() : null,
        WorkerVolume = kind == RunnerKind.Subscription ? "sofa-worker-mine" : null,
    };

    private static Run RunIn(Sandbox sandbox, string model = "haiku", ReasoningEffort? effort = null)
    {
        var run = Run.From(new StartRun(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), PhaseName.Implement, Guid.NewGuid(),
            Level.Easy, null, [Vendor.Anthropic], sandbox, Guid.NewGuid(), Priority.None, "Build it.", 2), DateTimeOffset.UnixEpoch);
        run.StartOn(Guid.NewGuid(), new MappedModel(Vendor.Anthropic, Level.Easy, model, effort), DateTimeOffset.UnixEpoch);
        return run;
    }

    private static IReadOnlyList<string> AllowedTools(WorkerContainerSpec spec) => spec.Command.Skip(4).ToList();

    [Fact]
    public void A_subscription_Run_mounts_its_Users_volume_checks_the_sign_in_and_holds_no_API_key()
    {
        var spec = SpecOf(RunIn(Sandbox.ReadOnly), RunnerOf(RunnerKind.Subscription), Secrets(null));

        Assert.Equal(new WorkerVolume("sofa-worker-mine", "/claude"), spec.Volume);
        Assert.Equal("yes", spec.Environment["SOFA_CHECK_SIGN_IN"]);
        Assert.DoesNotContain("ANTHROPIC_API_KEY", spec.Environment.Keys);
    }

    [Fact]
    public void Every_Run_waits_for_the_go_ahead_before_it_clones_so_the_relay_knows_what_its_address_may_reach_first()
    {
        var implementing = SpecOf(RunIn(Sandbox.OwnBranch), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey, PushingItsOwnBranch));

        Assert.Equal(ApiKey, implementing.Environment["ANTHROPIC_API_KEY"]);
        Assert.True(WorkerCommand.Script.IndexOf("read -r go", StringComparison.Ordinal)
            < WorkerCommand.Script.IndexOf("git clone", StringComparison.Ordinal));
        Assert.True(WorkerCommand.Script.IndexOf("claude auth status", StringComparison.Ordinal)
            < WorkerCommand.Script.IndexOf("read -r go", StringComparison.Ordinal));
    }

    [Fact]
    public void An_API_key_Run_mounts_no_volume_and_has_its_key()
    {
        var spec = SpecOf(RunIn(Sandbox.ReadOnly), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey));

        Assert.Null(spec.Volume);
        Assert.Equal(ApiKey, spec.Environment["ANTHROPIC_API_KEY"]);
        Assert.DoesNotContain("SOFA_CHECK_SIGN_IN", spec.Environment.Keys);
    }

    [Fact]
    public void A_subscription_Run_with_an_API_key_is_never_started()
    {
        Assert.Throws<InvalidOperationException>(() =>
            SpecOf(RunIn(Sandbox.ReadOnly), RunnerOf(RunnerKind.Subscription), Secrets(ApiKey)));
    }

    [Fact]
    public void Claude_Code_runs_at_the_reasoning_effort_its_Level_maps_to_or_its_own_when_the_mapping_names_none()
    {
        var high = SpecOf(RunIn(Sandbox.ReadOnly, "opus", ReasoningEffort.High), RunnerOf(RunnerKind.Subscription), Secrets(null));
        var itsOwn = SpecOf(RunIn(Sandbox.ReadOnly, "opus"), RunnerOf(RunnerKind.Subscription), Secrets(null));

        Assert.Equal("high", high.Environment["SOFA_EFFORT"]);
        Assert.Equal("", itsOwn.Environment["SOFA_EFFORT"]);
        Assert.Contains("${SOFA_EFFORT:+--effort \"$SOFA_EFFORT\"}", WorkerCommand.Script);
    }

    [Fact]
    public void Claude_Code_runs_headless_on_the_Agents_model_with_only_Sofas_MCP_server_and_never_bare()
    {
        var spec = SpecOf(RunIn(Sandbox.ReadOnly, "claude-opus-5-5"), RunnerOf(RunnerKind.Subscription), Secrets(null));

        Assert.Equal("claude-opus-5-5", spec.Environment["SOFA_MODEL"]);
        Assert.Contains("--model \"$SOFA_MODEL\"", WorkerCommand.Script);
        Assert.Contains("--strict-mcp-config", WorkerCommand.Script);
        Assert.Contains("--output-format stream-json", WorkerCommand.Script);
        Assert.DoesNotContain("--bare", WorkerCommand.Script);
        Assert.DoesNotContain("--bare", spec.Command);
        Assert.Equal("http://172.30.0.2:8080/mcp", spec.Environment["SOFA_MCP_URL"]);
        Assert.Equal("false", spec.Environment["ENABLE_TOOL_SEARCH"]);
    }

    [Fact]
    public void No_Run_may_read_or_change_the_sign_in_on_its_volume_or_read_the_environment_of_its_processes()
    {
        Assert.Contains("Read(//claude/**)", WorkerCommand.NeverReachable);
        Assert.Contains("Edit(//claude/**)", WorkerCommand.NeverReachable);
        Assert.Contains("Write(//claude/**)", WorkerCommand.NeverReachable);
        Assert.Contains("Read(//proc/**)", WorkerCommand.NeverReachable);
        Assert.Contains("--disallowedTools 'Read(//claude/**)' 'Edit(//claude/**)' 'Write(//claude/**)' 'Read(//proc/**)'", WorkerCommand.Script);
    }

    [Fact]
    public void No_Run_may_change_gits_or_Claude_Codes_configuration_which_would_run_commands_of_its_own()
    {
        Assert.Contains("Edit(**/.git/**)", WorkerCommand.NeverReachable);
        Assert.Contains("Write(**/.git/**)", WorkerCommand.NeverReachable);
        Assert.Contains("Edit(**/.claude/**)", WorkerCommand.NeverReachable);
        Assert.Contains("Bash(git diff --no-index:*)", WorkerCommand.NeverReachable);
    }

    [Fact]
    public void A_read_only_Run_may_read_clone_and_call_Sofa_but_not_change_files_or_commit()
    {
        var tools = AllowedTools(SpecOf(RunIn(Sandbox.ReadOnly), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey)));

        Assert.Equal(["mcp__sofa__read_work_item", "mcp__sofa__ask", "mcp__sofa__finish",
            "mcp__sofa__read_glossary", "mcp__sofa__list_decisions", "mcp__sofa__read_decision", "Read", "Glob", "Grep"], tools.Take(9));
        Assert.Contains("Bash(git clone:*)", tools);
        Assert.DoesNotContain("Edit", tools);
        Assert.DoesNotContain("Bash(git commit:*)", tools);
        Assert.DoesNotContain("Bash(git push:*)", tools);
        Assert.DoesNotContain(tools, tool => tool is "Bash" or "Bash(git:*)");
    }

    [Fact]
    public void A_Review_Run_reads_the_Work_Items_branch_and_its_pull_request_but_changes_nothing()
    {
        var checkingOut = new RepositoryToken(RepositoryTokenValue, DateTimeOffset.UnixEpoch, ["acme/demo"], RepositoryAccess.Read, null, "sofa/DEMO-1");
        var spec = SpecOf(RunIn(Sandbox.ReadOnlyOnItsBranch), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey, checkingOut));
        var tools = AllowedTools(spec);

        Assert.Equal("sofa/DEMO-1", spec.Environment["SOFA_OWN_BRANCH"]);
        Assert.Contains("with the Work Item's branch, sofa/DEMO-1, checked out", spec.Environment["SOFA_BRIEF"]);
        Assert.Contains("It may read them, never push.", spec.Environment["SOFA_BRIEF"]);
        Assert.Contains("Bash(gh pr diff:*)", tools);
        Assert.Contains("Bash(gh pr view:*)", tools);
        Assert.DoesNotContain("Edit", tools);
        Assert.DoesNotContain("Bash(git commit:*)", tools);
        Assert.DoesNotContain("Bash(git push:*)", tools);
    }

    [Fact]
    public void A_read_only_Run_with_no_branch_to_check_out_starts_on_the_main_branch()
    {
        var spec = SpecOf(RunIn(Sandbox.ReadOnly), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey));

        Assert.Equal("", spec.Environment["SOFA_OWN_BRANCH"]);
        Assert.Contains(", on the main branch.", spec.Environment["SOFA_BRIEF"]);
    }

    [Fact]
    public void A_Run_on_its_own_branch_may_also_edit_and_use_git()
    {
        var tools = AllowedTools(SpecOf(RunIn(Sandbox.OwnBranch), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey)));

        Assert.Contains("Edit", tools);
        Assert.Contains("Bash(git commit:*)", tools);
        Assert.Contains("Bash(git push:*)", tools);
        Assert.DoesNotContain(tools, tool => tool is "Bash" or "Bash(git:*)" or "Bash(git config:*)");
    }

    [Fact]
    public void The_Brief_names_Sofas_tools_so_the_Run_needs_no_turn_to_find_them()
    {
        var spec = SpecOf(RunIn(Sandbox.ReadOnly), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey));

        Assert.StartsWith("Build it.", spec.Environment["SOFA_BRIEF"]);
        Assert.Contains("- mcp__sofa__read_work_item: reads this Run's Work Item", spec.Environment["SOFA_BRIEF"]);
        Assert.Contains("- mcp__sofa__ask: ends this Run with a Question", spec.Environment["SOFA_BRIEF"]);
        Assert.Contains("- mcp__sofa__finish: ends this Run with one of its Phase's Outcomes", spec.Environment["SOFA_BRIEF"]);
        Assert.DoesNotContain("end_test_run", spec.Environment["SOFA_BRIEF"]);
        Assert.DoesNotContain("read_glossary", spec.Environment["SOFA_BRIEF"]);
    }

    [Fact]
    public void The_Brief_names_its_Phases_Outcomes_and_where_attachments_come_from()
    {
        var brief = SpecOf(RunIn(Sandbox.OwnBranch), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey, PushingItsOwnBranch)).Environment["SOFA_BRIEF"];

        Assert.Contains("- `implemented`: the change is built and its pull request opened", brief);
        Assert.DoesNotContain("`small`", brief);
        Assert.Contains("your working directory, /work", brief);
    }

    [Fact]
    public void A_Discussion_comments_Brief_names_its_steps_Outcomes()
    {
        var comment = Run.From(new StartRun(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), PhaseName.Plan, Guid.NewGuid(),
            Level.Medium, null, [Vendor.Anthropic], Sandbox.ReadOnly, Guid.NewGuid(), Priority.None, "Comment on it.", 2, Step: PatternStep.Comment), DateTimeOffset.UnixEpoch);

        var brief = SpecOf(comment, RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey)).Environment["SOFA_BRIEF"];

        Assert.Contains("- `agrees`: you stand behind the plan as it is", brief);
        Assert.Contains("- `objects`:", brief);
        Assert.DoesNotContain("`planned`", brief);
    }

    [Fact]
    public void An_attachment_is_copied_out_of_the_container_by_its_path_as_an_argument_never_in_the_script()
    {
        var command = WorkerCommand.CopyingOutAttachment("/work/a'; rm -rf / #.png", 1000);

        Assert.Equal(["sh", "-c"], command.Take(2));
        Assert.DoesNotContain("rm -rf", command[2]);
        Assert.Contains("realpath -e", command[2]);
        Assert.Contains("head -c 1001", command[2]);
        Assert.Equal("/work/a'; rm -rf / #.png", command[^1]);
    }

    [Fact]
    public void Docker_is_given_the_names_of_the_secrets_never_their_values()
    {
        var spec = SpecOf(RunIn(Sandbox.ReadOnly), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey));

        var arguments = DockerWorkerContainers.RunArguments(spec);

        Assert.DoesNotContain(arguments, argument => argument.Contains(RunToken, StringComparison.Ordinal));
        Assert.DoesNotContain(arguments, argument => argument.Contains(ApiKey, StringComparison.Ordinal));
        Assert.DoesNotContain(arguments, argument => argument.Contains(RepositoryTokenValue, StringComparison.Ordinal));
        Assert.Contains("GH_TOKEN", arguments);
        Assert.Contains("SOFA_RUN_TOKEN", arguments);
        Assert.Contains($"sofa.run={spec.Labels["sofa.run"]}", arguments);
        Assert.Equal(["sofa-worker", "sh", "-c", WorkerCommand.Script], arguments.SkipWhile(a => a != "sofa-worker").Take(4));
    }

    [Fact]
    public void A_container_that_ended_before_its_Run_says_how()
    {
        Assert.Equal("Its container ended with exit code 137 before the Run was ended.", RunsInContainers.WhyItFailed(new WorkerExit(137, "")));
        Assert.EndsWith(": out of memory", RunsInContainers.WhyItFailed(new WorkerExit(1, "out of memory\n")));
    }

    [Fact]
    public void A_Run_holds_its_Repository_token_for_git_and_its_Brief_says_what_it_may_push()
    {
        var readOnly = SpecOf(RunIn(Sandbox.ReadOnly), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey));
        var pushing = SpecOf(RunIn(Sandbox.OwnBranch), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey, PushingItsOwnBranch));

        Assert.Equal(RepositoryTokenValue, pushing.Environment["GH_TOKEN"]);
        Assert.Contains("credential.https://github.com.helper", WorkerCommand.Script);
        Assert.Contains("https://github.com/acme/demo.git, https://github.com/acme/api.git", pushing.Environment["SOFA_BRIEF"]);
        Assert.Contains("push only its own branch, sofa/DEMO-1", pushing.Environment["SOFA_BRIEF"]);
        Assert.Contains("read them, never push", readOnly.Environment["SOFA_BRIEF"]);
    }

    [Fact]
    public void A_Run_runs_on_the_internal_Worker_network_and_reaches_the_outside_only_through_the_relay()
    {
        var arguments = DockerWorkerContainers.RunArguments(SpecOf(RunIn(Sandbox.ReadOnly), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey)));

        Assert.Equal("sofa-workers-5159", arguments[arguments.ToList().IndexOf("--network") + 1]);
        Assert.Contains("--add-host=api.anthropic.com:172.30.0.2", arguments);
        Assert.Contains("--add-host=github.com:172.30.0.2", arguments);
        Assert.DoesNotContain(arguments, argument => argument.Contains("host-gateway", StringComparison.Ordinal));
    }

    [Fact]
    public void The_Repository_token_lives_in_a_file_git_and_gh_read_so_a_fresh_one_replaces_it_while_the_Run_runs()
    {
        var pushing = SpecOf(RunIn(Sandbox.OwnBranch), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey, PushingItsOwnBranch));

        Assert.Equal(WorkerCommand.GitHubCliConfiguration, pushing.Environment["GH_CONFIG_DIR"]);
        Assert.Contains($"> {WorkerCommand.RepositoryTokenFile}.next && mv -f", WorkerCommand.Script);
        Assert.Contains($"oauth_token: %s", WorkerCommand.Script);
        Assert.Contains("unset GH_TOKEN", WorkerCommand.Script);
        Assert.Contains($"password=$(cat {WorkerCommand.RepositoryTokenFile})", WorkerCommand.Script);
        Assert.True(WorkerCommand.Script.IndexOf("unset GH_TOKEN", StringComparison.Ordinal)
            < WorkerCommand.Script.IndexOf("exec claude", StringComparison.Ordinal));
    }

    [Fact]
    public void Implement_may_open_its_pull_request_build_and_start_the_software_and_screenshot_it_and_a_read_only_Run_none_of_it()
    {
        var implementing = SandboxTools.AllowedIn(Sandbox.OwnBranch);
        var reading = SandboxTools.AllowedIn(Sandbox.ReadOnly);
        string[] buildingAndScreenshotting =
        [
            "Bash(gh pr create:*)", "Bash(npm run:*)", "Bash(npm start:*)", "Bash(node:*)", "Bash(playwright screenshot:*)",
            "Bash(npm ci:*)", "Bash(npm install:*)",
            "Bash(dotnet restore:*)", "Bash(dotnet build:*)", "Bash(dotnet test:*)", "Bash(dotnet run:*)",
        ];

        Assert.All(buildingAndScreenshotting, tool => Assert.Contains(tool, implementing));
        Assert.All(buildingAndScreenshotting, tool => Assert.DoesNotContain(tool, reading));
        Assert.DoesNotContain("Bash(npm:*)", implementing);
        Assert.DoesNotContain("Bash(dotnet:*)", implementing);
        Assert.DoesNotContain("Bash(gh:*)", implementing);
        Assert.DoesNotContain("Bash(playwright screenshot:*)", SandboxTools.AllowedIn(Sandbox.IntegrationBranch));
    }

    [Fact]
    public void A_Showcase_drives_the_Preview_through_Playwrights_MCP_server_with_only_the_tools_that_run_no_code()
    {
        var showcasing = SandboxTools.AllowedIn(Sandbox.Showcase);
        string[] browsing =
        [
            "mcp__playwright__browser_navigate", "mcp__playwright__browser_click", "mcp__playwright__browser_type", "mcp__playwright__browser_press_key",
            "mcp__playwright__browser_wait_for", "mcp__playwright__browser_snapshot", "mcp__playwright__browser_take_screenshot",
        ];

        Assert.All(browsing, tool => Assert.Contains(tool, showcasing));
        Assert.Contains("Bash(gh pr diff:*)", showcasing);
        Assert.All(["Edit", "Write", "Bash(node:*)", "Bash(npm run:*)", "Bash(npx:*)", "Bash(playwright screenshot:*)", "Bash(git push:*)"],
            tool => Assert.DoesNotContain(tool, showcasing));
        Assert.DoesNotContain(showcasing, tool => tool.Contains("evaluate", StringComparison.Ordinal) || tool.Contains("run_code", StringComparison.Ordinal));
        Assert.All(["mcp__playwright__browser_evaluate", "mcp__playwright__browser_run_code_unsafe", "mcp__playwright__browser_file_upload"],
            tool => Assert.Contains(tool, WorkerCommand.NeverReachable));
        Assert.All(browsing, tool => Assert.DoesNotContain(tool, SandboxTools.AllowedIn(Sandbox.OwnBranch)));
    }

    [Fact]
    public void Only_a_Showcase_gets_the_browser_headless_saving_into_its_working_directory()
    {
        var showcasing = SpecOf(RunIn(Sandbox.Showcase), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey));
        var implementing = SpecOf(RunIn(Sandbox.OwnBranch), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey, PushingItsOwnBranch));

        Assert.Equal("yes", showcasing.Environment["SOFA_BROWSER"]);
        Assert.DoesNotContain("SOFA_BROWSER", implementing.Environment.Keys);
        Assert.Contains("\"playwright\":{\"type\":\"stdio\",\"command\":\"playwright-mcp\"", WorkerCommand.Script);
        Assert.Contains("\"--headless\"", WorkerCommand.Script);
        Assert.Contains("\"--isolated\"", WorkerCommand.Script);
        Assert.Contains("\"--output-dir\",\"/work\"", WorkerCommand.Script);
    }

    [Fact]
    public void An_Integrator_may_merge_commit_and_push_install_build_and_run_the_tests_but_not_screenshot()
    {
        var integrating = SandboxTools.AllowedIn(Sandbox.IntegrationBranch);

        Assert.All(
            ["Edit", "Bash(git merge:*)", "Bash(git commit:*)", "Bash(git push:*)", "Bash(npm ci:*)", "Bash(npm test:*)", "Bash(npm run:*)",
                "Bash(dotnet restore:*)", "Bash(dotnet test:*)"],
            tool => Assert.Contains(tool, integrating));
        Assert.DoesNotContain("Bash(playwright screenshot:*)", integrating);
    }

    [Fact]
    public void An_Integrators_Brief_names_every_branch_it_may_push()
    {
        var integrating = new RepositoryToken(RepositoryTokenValue, DateTimeOffset.UnixEpoch, ["acme/web"], RepositoryAccess.PushItsOwnBranch,
            "sofa/WEB-14", AlsoPushesTo: ["sofa/WEB-13", "sofa/WEB-15"]);

        var spec = SpecOf(RunIn(Sandbox.IntegrationBranch), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey, integrating));

        Assert.Contains("It may push only its own branch, sofa/WEB-14, and sofa/WEB-13 and sofa/WEB-15:", spec.Environment["SOFA_BRIEF"]);
        Assert.Equal("sofa/WEB-14", spec.Environment["SOFA_OWN_BRANCH"]);
    }

    [Fact]
    public void Implement_may_wait_for_and_ask_the_software_it_started_and_run_its_packages_tools_and_no_Sandbox_has_to_ask_to_look_around()
    {
        var implementing = SandboxTools.AllowedIn(Sandbox.OwnBranch);
        var reading = SandboxTools.AllowedIn(Sandbox.ReadOnly);
        string[] waitingForWhatItStarted =
        [
            "Bash(npx:*)", "Bash(curl -s http://localhost:*)", "Bash(curl -s http://127.0.0.1:*)",
            "Bash(curl http://localhost:*)", "Bash(curl http://127.0.0.1:*)",
            "Bash(curl -s localhost:*)", "Bash(curl -s 127.0.0.1:*)", "Bash(curl localhost:*)", "Bash(curl 127.0.0.1:*)",
        ];

        Assert.All(waitingForWhatItStarted, tool => Assert.Contains(tool, implementing));
        Assert.All(waitingForWhatItStarted, tool => Assert.DoesNotContain(tool, reading));
        Assert.All(["Bash(which:*)", "Bash(sleep:*)"], tool => Assert.Contains(tool, reading));
        Assert.All(["Bash(which:*)", "Bash(sleep:*)"], tool => Assert.Contains(tool, implementing));
        Assert.DoesNotContain("Bash(curl:*)", implementing);
        Assert.DoesNotContain(implementing, tool => tool.StartsWith("Bash(rm", StringComparison.Ordinal));
        Assert.DoesNotContain(reading, tool => tool.StartsWith("Bash(dotnet", StringComparison.Ordinal));
    }

    [Fact]
    public void Sofa_clones_the_Repositories_on_the_Runs_own_branch_and_starts_Claude_Code_in_the_clone_where_plain_git_commands_are_allowed()
    {
        var pushing = SpecOf(RunIn(Sandbox.OwnBranch), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey, PushingItsOwnBranch));
        var reading = SpecOf(RunIn(Sandbox.ReadOnly), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey));

        Assert.Equal(("acme/demo acme/api", "sofa/DEMO-1"), (pushing.Environment["SOFA_REPOSITORIES"], pushing.Environment["SOFA_OWN_BRANCH"]));
        Assert.Equal("", reading.Environment["SOFA_OWN_BRANCH"]);
        Assert.Contains("git clone --quiet \"https://github.com/$repository.git\" \"$clone\" >&2", WorkerCommand.Script);
        Assert.Contains("checkout --quiet -B \"$SOFA_OWN_BRANCH\" \"origin/$SOFA_OWN_BRANCH\"", WorkerCommand.Script);
        Assert.True(WorkerCommand.Script.IndexOf("[ -d \"$first/.git\" ] && cd \"$first\"", StringComparison.Ordinal)
            < WorkerCommand.Script.IndexOf("exec claude", StringComparison.Ordinal));
        Assert.Contains("--add-dir /work", WorkerCommand.Script);
        Assert.Contains("The Run starts in /work/demo. Run git there as plain `git <command>`", pushing.Environment["SOFA_BRIEF"]);
        Assert.Contains("with your own branch, sofa/DEMO-1, checked out", pushing.Environment["SOFA_BRIEF"]);
        Assert.Contains("into /work/<its name>: /work/demo, on the main branch.", reading.Environment["SOFA_BRIEF"]);
    }

    [Fact]
    public void A_childs_Run_starts_its_own_branch_from_its_Integration_branch_when_it_has_none_yet()
    {
        var start = new StartRun(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), PhaseName.Implement, Guid.NewGuid(),
            Level.Hard, null, [Vendor.Anthropic], Sandbox.OwnBranch, Guid.NewGuid(), Priority.None, "Build it.", 2, "DEMO-2", StartsFrom: "sofa/DEMO-1");
        var child = SpecOf(Run.From(start, DateTimeOffset.UnixEpoch), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey, PushingItsOwnBranch));
        var unsplit = SpecOf(RunIn(Sandbox.OwnBranch), RunnerOf(RunnerKind.ApiKey), Secrets(ApiKey, PushingItsOwnBranch));

        Assert.Equal("sofa/DEMO-1", child.Environment["SOFA_STARTS_FROM"]);
        Assert.Equal("", unsplit.Environment["SOFA_STARTS_FROM"]);
        Assert.Contains("checkout --quiet -b \"$SOFA_OWN_BRANCH\" \"origin/$SOFA_STARTS_FROM\"", WorkerCommand.Script);
        Assert.Contains("checked out: as pushed before, or else new from the Integration branch sofa/DEMO-1.", child.Environment["SOFA_BRIEF"]);
        Assert.Contains("checked out: as pushed before, or else new from the main branch.", unsplit.Environment["SOFA_BRIEF"]);
    }
}
