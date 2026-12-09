using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Execution.Runners;
using Sofa.Execution.Runs;
using Sofa.Execution.Workers.Codex;
using Sofa.Execution.Workers;

namespace Sofa.UnitTests.Execution.Workers.Codex;

public class CodexCommandTests
{
    private const string RunToken = "eyJ.run-token.sig";
    private const string ApiKey = "sk-proj-the-runners-key";
    private const string RepositoryTokenValue = "ghs_repository-token";

    private static readonly WorkerOptions Options = new() { AgentGatewayAddress = "http://host.docker.internal:5159" };

    private static readonly WorkerPlacement Placement =
        EgressRelay.PlacementBehind("sofa-workers-5159", "172.30.0.2", ["github.com"], []);

    private static readonly RunsForwarder Forwarder =
        new("sofa-forwarder-run", new Uri("http://172.30.0.9:8080/v1"), "sofa_forwarder_secret_abcdefghijklmnopqrstuvwxyz");

    private static readonly RepositoryToken ReadOnly =
        new(RepositoryTokenValue, DateTimeOffset.UnixEpoch, ["acme/demo"], RepositoryAccess.Read, null);

    private static readonly RepositoryToken PushingItsOwnBranch =
        new(RepositoryTokenValue, DateTimeOffset.UnixEpoch, ["acme/demo"], RepositoryAccess.PushItsOwnBranch, "sofa/DEMO-1");

    private static Runner OpenAIRunner(RunnerKind kind = RunnerKind.ApiKey) => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        Name = "The Team's OpenAI key",
        Kind = kind,
        Vendor = Vendor.OpenAI,
        OwnerUserId = Guid.NewGuid(),
        RunsAtOnce = 1,
        ApiKeyId = kind == RunnerKind.ApiKey ? Guid.NewGuid() : null,
        WorkerVolume = kind == RunnerKind.Subscription ? "sofa-worker-chatgpt" : null,
    };

    private static Run CodexRunIn(Sandbox sandbox, ReasoningEffort? effort = ReasoningEffort.Low)
    {
        var run = Run.From(new StartRun(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), PhaseName.Implement, Guid.NewGuid(),
            Level.Easy, Vendor.OpenAI, [Vendor.Anthropic, Vendor.OpenAI], sandbox, Guid.NewGuid(), Priority.None, "Build it.", 2), DateTimeOffset.UnixEpoch);
        run.StartOn(Guid.NewGuid(), new MappedModel(Vendor.OpenAI, Level.Easy, "gpt-6.1-terra", effort), DateTimeOffset.UnixEpoch);
        return run;
    }

    private static WorkerContainerSpec SpecOf(Sandbox sandbox, RepositoryToken? repositories = null, ReasoningEffort? effort = ReasoningEffort.Low) =>
        WorkerCommand.For(CodexRunIn(sandbox, effort), OpenAIRunner(), new RunSecrets(RunToken, ApiKey, repositories ?? ReadOnly), Placement, Options, Forwarder);

    [Fact]
    public void A_Codex_Run_starts_in_Codexs_image_and_runs_Codex_never_Claude_Code()
    {
        var spec = SpecOf(Sandbox.ReadOnly);

        Assert.Equal("sofa-worker-codex", spec.Image);
        Assert.Equal(["sh", "-c", CodexCommand.Script, "sofa-run"], spec.Command);
        Assert.Contains("codex exec --json --ephemeral --strict-config --skip-git-repo-check --add-dir /work \"$SOFA_BRIEF\" < /dev/null", CodexCommand.Script);
        Assert.DoesNotContain("claude", CodexCommand.Script);
        Assert.DoesNotContain("--trust", CodexCommand.Script);
    }

    [Fact]
    public void The_Runners_API_key_never_enters_the_container_only_the_forwarders_secret_of_this_Run()
    {
        var spec = SpecOf(Sandbox.OwnBranch, PushingItsOwnBranch);

        Assert.DoesNotContain(spec.Environment, variable => variable.Value.Contains(ApiKey, StringComparison.Ordinal));
        Assert.DoesNotContain("ANTHROPIC_API_KEY", spec.Environment.Keys);
        Assert.DoesNotContain("OPENAI_API_KEY", spec.Environment.Keys);
        Assert.DoesNotContain("CODEX_API_KEY", spec.Environment.Keys);
        Assert.Equal(Forwarder.Secret, spec.Environment["SOFA_FORWARDER_SECRET"]);
        Assert.Null(spec.Volume);
    }

    [Fact]
    public void Codex_runs_on_an_API_key_only_through_its_Runs_forwarder()
    {
        Assert.Throws<InvalidOperationException>(() =>
            WorkerCommand.For(CodexRunIn(Sandbox.ReadOnly), OpenAIRunner(), new RunSecrets(RunToken, ApiKey, ReadOnly), Placement, Options));
    }

    [Fact]
    public void Codex_on_a_ChatGPT_plan_isnt_run_yet()
    {
        var refused = Assert.Throws<InvalidOperationException>(() =>
            WorkerCommand.For(CodexRunIn(Sandbox.ReadOnly), OpenAIRunner(RunnerKind.Subscription), new RunSecrets(RunToken, null, ReadOnly), Placement, Options));

        Assert.Equal("Sofa doesn't run Codex on a ChatGPT plan yet; an OpenAI API key Runner runs it.", refused.Message);
    }

    [Fact]
    public void The_container_starts_as_root_to_set_the_clone_up_and_Codex_runs_as_the_worker_user_with_no_new_privileges()
    {
        var spec = SpecOf(Sandbox.ReadOnly);

        Assert.Equal("root", spec.User);
        Assert.Contains("--user", DockerWorkerContainers.RunArguments(spec));
        Assert.Contains("exec setpriv --reuid=worker --regid=worker --init-groups --no-new-privs env HOME=/home/worker codex exec", CodexCommand.Script);
    }

    [Fact]
    public void A_Sandbox_that_pushes_nothing_leaves_its_clone_to_root_readable_only_and_Implement_hands_it_to_the_worker()
    {
        var reading = SpecOf(Sandbox.ReadOnly);
        var implementing = SpecOf(Sandbox.OwnBranch, PushingItsOwnBranch);

        Assert.Equal("no", reading.Environment["SOFA_CLONE_WRITABLE"]);
        Assert.Equal("yes", implementing.Environment["SOFA_CLONE_WRITABLE"]);
        Assert.Contains("chown -R worker:worker \"$clone\"", CodexCommand.Script);
        Assert.Contains("chmod -R a+rX,go-w \"$clone\"", CodexCommand.Script);
        Assert.True(CodexCommand.Script.IndexOf("read -r go", StringComparison.Ordinal)
            < CodexCommand.Script.IndexOf("git clone", StringComparison.Ordinal));
    }

    [Fact]
    public void Gits_configuration_is_the_systems_which_root_keeps_so_the_agent_cant_change_what_git_runs()
    {
        Assert.Contains("git config --file /etc/gitconfig credential.https://github.com.helper", CodexCommand.Script);
        Assert.Contains("git config --file /etc/gitconfig safe.directory '*'", CodexCommand.Script);
        Assert.Contains("chmod 644 /etc/gitconfig", CodexCommand.Script);
        Assert.Contains("unset GH_TOKEN", CodexCommand.Script);
    }

    [Fact]
    public void Codex_keeps_its_configuration_and_rules_in_its_home_which_the_container_writes_before_the_go_ahead()
    {
        var spec = SpecOf(Sandbox.ReadOnly);

        Assert.Equal(CodexCommand.Home, spec.Environment["CODEX_HOME"]);
        Assert.Equal(CodexConfiguration.Rules, spec.Environment["SOFA_CODEX_RULES"]);
        Assert.Contains("model = \"gpt-6.1-terra\"", spec.Environment["SOFA_CODEX_CONFIG"]);
        Assert.Contains($"> {CodexCommand.Home}/config.toml", CodexCommand.Script);
        Assert.Contains($"> {CodexCommand.Home}/rules/sofa.rules", CodexCommand.Script);
        Assert.True(CodexCommand.Script.IndexOf("config.toml", StringComparison.Ordinal)
            < CodexCommand.Script.IndexOf("read -r go", StringComparison.Ordinal));
    }

    [Fact]
    public void The_Brief_is_Codexs_prompt_and_names_Sofas_tools_by_their_MCP_names_without_Claude_Codes_git_advice()
    {
        var brief = SpecOf(Sandbox.ReadOnly).Environment["SOFA_BRIEF"];

        Assert.StartsWith("Build it.", brief);
        Assert.Contains("- mcp__sofa__finish: ends this Run", brief);
        Assert.DoesNotContain("Claude Code", brief);
        Assert.DoesNotContain("with no need to search for them", brief);
    }

    [Fact]
    public void The_Transcript_lists_Sofas_tools_and_says_any_command_runs_in_the_container()
    {
        Assert.Equal(
            ["mcp__sofa__read_work_item", "mcp__sofa__ask", "mcp__sofa__finish", "mcp__sofa__read_glossary", "mcp__sofa__list_decisions",
             "mcp__sofa__read_decision", "any command in its container"],
            CodexCommand.ToolsAllowedIn(Sandbox.ReadOnly));
        Assert.Contains("mcp__playwright__browser_navigate", CodexCommand.ToolsAllowedIn(Sandbox.Showcase));
    }
}
