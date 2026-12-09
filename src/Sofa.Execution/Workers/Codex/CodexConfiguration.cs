using System.Text.Encodings.Web;
using System.Text.Json;
using Sofa.Contracts.AgentGateway;
using Sofa.Contracts.Flow;

namespace Sofa.Execution.Workers.Codex;

public static class CodexConfiguration
{
    public const string Provider = "sofa";
    public const string ForwarderSecretVariable = "SOFA_FORWARDER_SECRET";
    public const string RunTokenVariable = "SOFA_RUN_TOKEN";

    private static readonly JsonSerializerOptions AsATomlBasicString = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly string[] CommandsThatRead =
        ["cat", "head", "tail", "less", "more", "grep", "sed", "awk", "base64", "xxd", "od", "strings", "cp", "tar", "ls", "find"];

    private static readonly string[] WhatCodexsHomeHolds =
        [CodexCommand.Home, $"{CodexCommand.Home}/", $"{CodexCommand.Home}/auth.json", $"{CodexCommand.Home}/config.toml"];

    private static readonly string[] OnTheVolumesChatGptSignIn =
        ["forced_login_method = \"chatgpt\"", "cli_auth_credentials_store = \"file\""];

    public static readonly string Rules = $"""
        prefix_rule(pattern = ["git", "config"], decision = "forbidden", justification = "Sofa set git up for this Run; a Run never changes git's configuration.")
        prefix_rule(pattern = ["git", ["-c", "--config-env"]], decision = "forbidden", justification = "Sofa set git up for this Run; a Run never changes git's configuration.")
        prefix_rule(pattern = [{Strings(CommandsThatRead)}, {Strings(WhatCodexsHomeHolds)}], decision = "forbidden", justification = "Codex's home is Sofa's, not the Run's to read.")
        """;

    public static string For(string model, string? reasoningEffort, Sandbox sandbox, bool clonesWritable, Uri agentGateway, Uri? forwarder)
    {
        var lines = new List<string>
        {
            $"model = {String(model)}",
        };
        if (reasoningEffort is not null)
        {
            lines.Add($"model_reasoning_effort = {String(reasoningEffort)}");
        }

        lines.AddRange(forwarder is null ? OnTheVolumesChatGptSignIn : [$"model_provider = {String(Provider)}"]);
        lines.AddRange(
        [
            "approval_policy = \"never\"",
            "sandbox_mode = \"danger-full-access\"",
            "check_for_update_on_startup = false",
            $"developer_instructions = {String(SandboxRules(clonesWritable))}",
        ]);
        if (forwarder is not null)
        {
            lines.AddRange(
            [
                "",
                $"[model_providers.{Provider}]",
                "name = \"Sofa's forwarder\"",
                $"base_url = {String(forwarder.ToString())}",
                $"env_key = {String(ForwarderSecretVariable)}",
                "wire_api = \"responses\"",
                "",
                $"[model_providers.{Provider}.capabilities]",
                "remote_compaction = \"v2\"",
            ]);
        }

        lines.AddRange(
        [
            "",
            "[shell_environment_policy]",
            "inherit = \"all\"",
            "ignore_default_excludes = false",
            "",
            "[analytics]",
            "enabled = false",
            "",
            "[feedback]",
            "enabled = false",
            "",
            $"[mcp_servers.{SofaTools.Server}]",
            $"url = {String(agentGateway.ToString())}",
            $"bearer_token_env_var = {String(RunTokenVariable)}",
            "required = true",
            "default_tools_approval_mode = \"approve\"",
            $"enabled_tools = {Strings(SofaTools.AllowedIn(sandbox).Select(tool => tool.Name))}",
        ]);
        if (sandbox == Sandbox.Showcase)
        {
            lines.AddRange(
            [
                "",
                $"[mcp_servers.{WorkerCommand.BrowserServer}]",
                $"command = {String(WorkerCommand.BrowserCommand)}",
                $"args = {Strings(WorkerCommand.BrowserArguments)}",
                "required = true",
                "default_tools_approval_mode = \"approve\"",
                $"enabled_tools = {Strings(SandboxTools.BrowserToolsThatRunNoCode)}",
            ]);
        }

        return string.Join('\n', lines) + "\n";
    }

    private static string SandboxRules(bool clonesWritable) =>
        "You run as a Run of Sofa, in a container of its own that is your Sandbox. "
        + (clonesWritable
            ? "You may change your clones, commit and push your own branch as the Brief says. "
            : "Your clones are read-only: this Run changes no file in them and pushes nothing. ")
        + $"Never run `git config` or `git -c`, and never read Codex's home, {CodexCommand.Home}, or /proc. "
        + "Reach Sofa only through its tools, and end the Run with its finish or ask tool.";

    private static string String(string value) => JsonSerializer.Serialize(value, AsATomlBasicString);

    private static string Strings(IEnumerable<string> values) => $"[{string.Join(", ", values.Select(String))}]";
}
