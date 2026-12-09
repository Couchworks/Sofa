using Sofa.Contracts.AgentGateway;
using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Execution.Runners;
using Sofa.Execution.Runs;

namespace Sofa.Execution.Workers.Codex;

public static class CodexCommand
{
    public const string Home = "/codex";
    public const string StartsAs = "root";
    public const string AnyCommand = "any command in its container";

    private const string GitConfiguration = "/etc/gitconfig";

    public static readonly string Script = $$"""
        set -u
        umask 077
        mkdir -p {{WorkerCommand.SofasOwnFiles}}
        {{WorkerCommand.KeepingTheRepositoryToken("GH_TOKEN")}}
        unset GH_TOKEN
        if command -v git >/dev/null 2>&1; then
        {{WorkerCommand.SettingGitUp($"--file {GitConfiguration}")}}
          git config --file {{GitConfiguration}} safe.directory '*'
          chmod 644 {{GitConfiguration}}
        fi
        if [ "${SOFA_CHECK_SIGN_IN:-}" = yes ]; then
        {{CodexLoginStatus.Script}}
        fi
        mkdir -p {{Home}}/rules
        printf '%s\n' "$SOFA_CODEX_CONFIG" > {{Home}}/config.toml
        printf '%s\n' "$SOFA_CODEX_RULES" > {{Home}}/rules/sofa.rules
        chown -R {{WorkerCommand.WorkerUser}}:{{WorkerCommand.WorkerUser}} {{Home}}
        unset SOFA_CODEX_CONFIG SOFA_CODEX_RULES
        {{WorkerCommand.WaitingForTheGoAhead}}
        {{WorkerCommand.Cloning(
            $"if [ \"$SOFA_CLONE_WRITABLE\" = yes ]; then chown -R {WorkerCommand.WorkerUser}:{WorkerCommand.WorkerUser} \"$clone\"; else chmod -R a+rX,go-w \"$clone\"; fi")}}
        exec setpriv --reuid={{WorkerCommand.WorkerUser}} --regid={{WorkerCommand.WorkerUser}} --init-groups --no-new-privs env HOME=/home/{{WorkerCommand.WorkerUser}} codex exec --json --ephemeral --strict-config --skip-git-repo-check --add-dir {{WorkerCommand.WorkingDirectory}} "$SOFA_BRIEF" < /dev/null
        """;

    public static IReadOnlyList<string> ToolsAllowedIn(Sandbox sandbox) =>
    [
        .. SofaTools.AllowedIn(sandbox).Select(tool => tool.AsClaudeCodeNamesIt),
        .. sandbox == Sandbox.Showcase ? SandboxTools.BrowsingThePreview : [],
        AnyCommand,
    ];

    public static WorkerContainerSpec For(
        Run run, Runner runner, RunSecrets secrets, WorkerPlacement placement, WorkerOptions options, RunsForwarder? forwarder)
    {
        var onAChatGptPlan = runner.Kind == RunnerKind.Subscription;
        if (onAChatGptPlan && (forwarder is not null || secrets.ApiKey is not null))
        {
            throw new InvalidOperationException("Codex on a ChatGPT plan spends its volume's sign-in, never an API key or a forwarder.");
        }

        if (!onAChatGptPlan && forwarder is null)
        {
            throw new InvalidOperationException("Codex reaches OpenAI on an API key only through its Run's forwarder, which holds the key.");
        }

        var clonesWritable = secrets.Repositories.Access == RepositoryAccess.PushItsOwnBranch;
        var environment = WorkerCommand.EnvironmentOfEveryRun(run, secrets, Vendor.OpenAI);
        environment["CODEX_HOME"] = Home;
        environment["SOFA_CODEX_CONFIG"] = CodexConfiguration.For(
            WorkerCommand.ModelOf(run), run.ReasoningEffort?.ToString().ToLowerInvariant(), run.Sandbox, clonesWritable,
            new Uri(placement.AgentGateway, SofaTools.McpPath), forwarder?.Address);
        environment["SOFA_CODEX_RULES"] = CodexConfiguration.Rules;
        environment["SOFA_CLONE_WRITABLE"] = clonesWritable ? "yes" : "no";
        if (onAChatGptPlan)
        {
            environment["SOFA_CHECK_SIGN_IN"] = "yes";
        }
        else
        {
            environment[CodexConfiguration.ForwarderSecretVariable] = forwarder!.Secret;
        }

        return new WorkerContainerSpec(
            WorkerCommand.ContainerNameOf(run.Id),
            options.CodexImage,
            onAChatGptPlan ? new WorkerVolume(runner.WorkerVolume!, Home) : null,
            environment,
            ["sh", "-c", Script, "sofa-run"],
            new Dictionary<string, string> { [WorkerCommand.RunLabel] = run.Id.ToString() },
            placement.Network,
            StartsAs);
    }
}
