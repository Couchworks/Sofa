using Sofa.Contracts.Flow;
using Sofa.Execution.Workers.Codex;

namespace Sofa.UnitTests.Execution.Workers.Codex;

public class CodexConfigurationTests
{
    private static readonly Uri AgentGateway = new("http://172.30.0.2:8080/mcp");
    private static readonly Uri Forwarder = new("http://172.30.0.9:8080/v1");

    private static string ConfigurationOf(Sandbox sandbox, string model = "gpt-6.1-terra", string? effort = "low", bool clonesWritable = false) =>
        CodexConfiguration.For(model, effort, sandbox, clonesWritable, AgentGateway, Forwarder);

    [Fact]
    public void Codex_runs_the_mapped_model_at_its_effort_through_the_forwarder_as_the_sofa_provider()
    {
        var configuration = ConfigurationOf(Sandbox.ReadOnly);

        Assert.Contains("model = \"gpt-6.1-terra\"\n", configuration);
        Assert.Contains("model_reasoning_effort = \"low\"\n", configuration);
        Assert.Contains("model_provider = \"sofa\"\n", configuration);
        Assert.Contains("[model_providers.sofa]\n", configuration);
        Assert.Contains("base_url = \"http://172.30.0.9:8080/v1\"\n", configuration);
        Assert.Contains("env_key = \"SOFA_FORWARDER_SECRET\"\n", configuration);
        Assert.Contains("wire_api = \"responses\"\n", configuration);
        Assert.Contains("[model_providers.sofa.capabilities]\nremote_compaction = \"v2\"\n", configuration);
        Assert.DoesNotContain("model_reasoning_effort", ConfigurationOf(Sandbox.ReadOnly, effort: null));
    }

    [Fact]
    public void Codex_never_asks_runs_its_commands_in_the_container_alone_and_sends_no_analytics()
    {
        var configuration = ConfigurationOf(Sandbox.ReadOnly);

        Assert.Contains("approval_policy = \"never\"\n", configuration);
        Assert.Contains("sandbox_mode = \"danger-full-access\"\n", configuration);
        Assert.Contains("[analytics]\nenabled = false\n", configuration);
        Assert.Contains("[feedback]\nenabled = false\n", configuration);
        Assert.Contains("check_for_update_on_startup = false\n", configuration);
    }

    [Fact]
    public void Codexs_commands_run_without_the_variables_that_hold_keys_secrets_or_tokens()
    {
        Assert.Contains("[shell_environment_policy]\ninherit = \"all\"\nignore_default_excludes = false\n", ConfigurationOf(Sandbox.OwnBranch));
    }

    [Fact]
    public void Sofas_MCP_server_is_the_Agent_Gateway_with_the_Run_token_from_the_environment_and_only_the_Sandboxs_tools()
    {
        var configuration = ConfigurationOf(Sandbox.ReadOnly);

        Assert.Contains(
            "[mcp_servers.sofa]\nurl = \"http://172.30.0.2:8080/mcp\"\nbearer_token_env_var = \"SOFA_RUN_TOKEN\"\nrequired = true\n"
            + "default_tools_approval_mode = \"approve\"\n"
            + "enabled_tools = [\"read_work_item\", \"ask\", \"finish\", \"read_glossary\", \"list_decisions\", \"read_decision\"]\n",
            configuration);
        Assert.DoesNotContain("playwright", configuration);
    }

    [Fact]
    public void A_Showcase_reaches_the_browser_as_a_stdio_MCP_server_with_only_the_tools_that_run_no_code()
    {
        var configuration = ConfigurationOf(Sandbox.Showcase);

        Assert.Contains("[mcp_servers.playwright]\ncommand = \"playwright-mcp\"\n", configuration);
        Assert.Contains("args = [\"--headless\", \"--browser\", \"chromium\", \"--no-sandbox\", \"--isolated\", \"--output-dir\", \"/work\"]\n", configuration);
        Assert.Contains("enabled_tools = [\"browser_navigate\", \"browser_click\", \"browser_type\", \"browser_press_key\", \"browser_wait_for\", \"browser_snapshot\", \"browser_take_screenshot\"]\n", configuration);
        Assert.DoesNotContain("browser_evaluate", configuration);
    }

    [Fact]
    public void Sofas_Sandbox_rules_reach_Codex_as_developer_instructions_saying_whether_it_may_change_its_clones()
    {
        var reading = ConfigurationOf(Sandbox.ReadOnly);
        var implementing = ConfigurationOf(Sandbox.OwnBranch, clonesWritable: true);

        Assert.Contains("developer_instructions = \"", reading);
        Assert.Contains("Your clones are read-only", reading);
        Assert.Contains("You may change your clones", implementing);
        Assert.Contains("Never run `git config`", reading);
    }

    [Fact]
    public void A_value_is_written_as_a_TOML_string_so_a_model_name_cant_add_a_key()
    {
        var configuration = ConfigurationOf(Sandbox.ReadOnly, model: "gpt\"\napproval_policy = \"on-request");

        Assert.Contains("model = \"gpt\\\"\\napproval_policy = \\\"on-request\"\n", configuration);
        Assert.Single(configuration.Split('\n'), line => line.StartsWith("approval_policy", StringComparison.Ordinal));
    }

    [Fact]
    public void The_rules_forbid_changing_gits_configuration_and_reading_Codexs_home()
    {
        Assert.Contains("prefix_rule(pattern = [\"git\", \"config\"], decision = \"forbidden\"", CodexConfiguration.Rules);
        Assert.Contains("prefix_rule(pattern = [\"git\", [\"-c\", \"--config-env\"]], decision = \"forbidden\"", CodexConfiguration.Rules);
        Assert.Contains("\"/codex/auth.json\"", CodexConfiguration.Rules);
        Assert.Contains("\"/codex/config.toml\"", CodexConfiguration.Rules);
    }
}
