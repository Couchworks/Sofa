using System.Text.Json;
using Sofa.Contracts.AgentGateway;
using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Execution.Runners;
using Sofa.Execution.Runs;
using Sofa.Execution.Workers.Codex;

namespace Sofa.Execution.Workers;

public static class WorkerCommand
{
    public const string WhereClaudeCodeKeepsItsSignIn = "/claude";
    public const string WorkingDirectory = "/work";
    public const int AttachmentOutsideTheWorkingDirectory = 3;
    public const int NoSuchAttachment = 4;
    public const string GoAhead = "start";
    public const string DontStart = "stop";
    public const int ExitWithoutStarting = 75;
    public const string RunLabel = "sofa.run";

    public const string ContainerNamePrefix = "sofa-run-";

    public static readonly IReadOnlyList<string> NeverReachable =
    [
        $"Read(/{WhereClaudeCodeKeepsItsSignIn}/**)",
        $"Edit(/{WhereClaudeCodeKeepsItsSignIn}/**)",
        $"Write(/{WhereClaudeCodeKeepsItsSignIn}/**)",
        "Read(//proc/**)",
        "Edit(**/.git/**)",
        "Write(**/.git/**)",
        "Edit(**/.claude/**)",
        "Write(**/.claude/**)",
        "Bash(git diff --no-index:*)",
        "mcp__playwright__browser_evaluate",
        "mcp__playwright__browser_run_code_unsafe",
        "mcp__playwright__browser_file_upload",
    ];

    public const string WorkerUser = "worker";
    public const string SofasOwnFiles = "/tmp/sofa";
    public const string RepositoryTokenFile = $"{SofasOwnFiles}/github-token";
    public const string GitHubCliConfiguration = $"{SofasOwnFiles}/gh";
    public const string FreshRepositoryToken = "SOFA_FRESH_GITHUB_TOKEN";

    public static string ContainerNameOf(Guid runId) => $"{ContainerNamePrefix}{runId}";

    public static IReadOnlyList<string> HostsBeyondTheDefaultsOf(Run run, Runner runner) =>
    [
        .. runner.Kind == RunnerKind.Subscription ? WhatWorkersReach.SignInOf(runner.Vendor) : [],
        .. WhatWorkersReach.HostsBeyondTheDefaultsFor(run.Sandbox, run.PackageHosts, run.PreviewAddress),
    ];

    public static string KeepingTheRepositoryToken(string variable) =>
        $$"""
        mkdir -p {{GitHubCliConfiguration}}
        printf '%s' "${{variable}}" > {{RepositoryTokenFile}}.next && mv -f {{RepositoryTokenFile}}.next {{RepositoryTokenFile}}
        printf 'github.com:\n    oauth_token: %s\n    user: x-access-token\n    git_protocol: https\n' "${{variable}}" > {{GitHubCliConfiguration}}/hosts.yml.next && mv -f {{GitHubCliConfiguration}}/hosts.yml.next {{GitHubCliConfiguration}}/hosts.yml
        [ "$(id -u)" != 0 ] || chown -R {{WorkerUser}}:{{WorkerUser}} {{SofasOwnFiles}}
        """;

    public static string SettingGitUp(string whichConfiguration) =>
        $$"""
          git config {{whichConfiguration}} credential.https://github.com.helper '!f() { test "$1" = get && echo username=x-access-token && echo "password=$(cat {{RepositoryTokenFile}})"; }; f'
          git config {{whichConfiguration}} user.name "Sofa Run $SOFA_RUN_ID"
          git config {{whichConfiguration}} user.email "run-$SOFA_RUN_ID@runs.sofa.invalid"
        """;

    public static readonly string WaitingForTheGoAhead = $"""
        read -r go || exit {ExitWithoutStarting}
        [ "$go" = {GoAhead} ] || exit {ExitWithoutStarting}
        """;

    public static string Cloning(string afterEachClone = ":") =>
        $$"""
        cd {{WorkingDirectory}}
        if command -v git >/dev/null 2>&1; then
          for repository in $SOFA_REPOSITORIES; do
            clone={{WorkingDirectory}}/${repository#*/}
            git clone --quiet "https://github.com/$repository.git" "$clone" >&2 || { echo "Sofa couldn't clone $repository." >&2; continue; }
            if [ -n "${SOFA_OWN_BRANCH:-}" ]; then
              if git -C "$clone" rev-parse --quiet --verify "refs/remotes/origin/$SOFA_OWN_BRANCH" >/dev/null; then
                git -C "$clone" checkout --quiet -B "$SOFA_OWN_BRANCH" "origin/$SOFA_OWN_BRANCH" >&2
              elif [ -n "${SOFA_STARTS_FROM:-}" ] && git -C "$clone" rev-parse --quiet --verify "refs/remotes/origin/$SOFA_STARTS_FROM" >/dev/null; then
                git -C "$clone" checkout --quiet -b "$SOFA_OWN_BRANCH" "origin/$SOFA_STARTS_FROM" >&2
              else
                git -C "$clone" checkout --quiet -b "$SOFA_OWN_BRANCH" >&2
              fi
            fi
            {{afterEachClone}}
          done
          first={{WorkingDirectory}}/${SOFA_REPOSITORIES%% *}
          first={{WorkingDirectory}}/${first##*/}
          [ -d "$first/.git" ] && cd "$first"
        fi
        """;

    public const string BrowserServer = "playwright";

    public const string BrowserCommand = "playwright-mcp";

    public static readonly IReadOnlyList<string> BrowserArguments =
        ["--headless", "--browser", "chromium", "--no-sandbox", "--isolated", "--output-dir", WorkingDirectory];

    private static readonly string Browser =
        $$""","{{BrowserServer}}":{"type":"stdio","command":"{{BrowserCommand}}","args":{{JsonSerializer.Serialize(BrowserArguments)}}}""";

    public static readonly string Script = $$"""
        set -u
        umask 077
        mkdir -p {{SofasOwnFiles}}
        browser=''
        [ "${SOFA_BROWSER:-}" = yes ] && browser='{{Browser}}'
        printf '{"mcpServers":{"{{SofaTools.Server}}":{"type":"http","url":"%s","headers":{"Authorization":"Bearer %s"} }%s } }' "$SOFA_MCP_URL" "$SOFA_RUN_TOKEN" "$browser" > {{SofasOwnFiles}}/mcp.json
        unset SOFA_RUN_TOKEN
        {{KeepingTheRepositoryToken("GH_TOKEN")}}
        unset GH_TOKEN
        if command -v git >/dev/null 2>&1; then
        {{SettingGitUp("--global")}}
        fi
        if [ "${SOFA_CHECK_SIGN_IN:-}" = yes ]; then
          claude auth status --json 2>/dev/null | tr -d '\n'
          echo
        fi
        {{WaitingForTheGoAhead}}
        {{Cloning()}}
        exec claude -p "$SOFA_BRIEF" --add-dir {{WorkingDirectory}} --model "$SOFA_MODEL" ${SOFA_EFFORT:+--effort "$SOFA_EFFORT"} --mcp-config {{SofasOwnFiles}}/mcp.json --strict-mcp-config --output-format stream-json --verbose --no-session-persistence --disallowedTools {{string.Join(' ', NeverReachable.Select(rule => $"'{rule}'"))}} --allowedTools "$@" < /dev/null
        """;

    public static WorkerContainerSpec For(
        Run run, Runner runner, RunSecrets secrets, WorkerPlacement placement, WorkerOptions options, RunsForwarder? forwarder = null) =>
        run.Vendor == Vendor.OpenAI
            ? CodexCommand.For(run, runner, secrets, placement, options, forwarder)
            : ClaudeCodeFor(run, runner, secrets, placement, options);

    public static Dictionary<string, string> EnvironmentOfEveryRun(Run run, RunSecrets secrets, Vendor vendor) => new()
    {
        ["SOFA_RUN_TOKEN"] = secrets.RunToken,
        ["SOFA_RUN_ID"] = run.Id.ToString(),
        ["SOFA_BRIEF"] = BriefFor(run.Brief, SofaTools.ListedInEveryBrief(run.Sandbox), PhaseOutcomes.Of(run.Phase, run.Step), secrets.Repositories, run.StartsFrom, vendor),
        ["GH_TOKEN"] = secrets.Repositories.Token,
        ["SOFA_REPOSITORIES"] = string.Join(' ', secrets.Repositories.Repositories),
        ["SOFA_OWN_BRANCH"] = secrets.Repositories.PushesTo ?? secrets.Repositories.ChecksOut ?? "",
        ["SOFA_STARTS_FROM"] = run.StartsFrom ?? "",
        ["GH_CONFIG_DIR"] = GitHubCliConfiguration,
        ["GH_PROMPT_DISABLED"] = "1",
        ["GH_NO_UPDATE_NOTIFIER"] = "1",
    };

    public static string ModelOf(Run run) =>
        run.Model ?? throw new InvalidOperationException("A Run is given its model when it starts on a Runner.");

    private static WorkerContainerSpec ClaudeCodeFor(Run run, Runner runner, RunSecrets secrets, WorkerPlacement placement, WorkerOptions options)
    {
        var onASubscription = runner.Kind == RunnerKind.Subscription;
        if (onASubscription == secrets.ApiKey is not null)
        {
            throw new InvalidOperationException("A subscription Run spends its volume's sign-in, and an API key Run its key: never both, never neither.");
        }

        var environment = EnvironmentOfEveryRun(run, secrets, Vendor.Anthropic);
        environment["SOFA_MCP_URL"] = new Uri(placement.AgentGateway, SofaTools.McpPath).ToString();
        environment["SOFA_MODEL"] = ModelOf(run);
        environment["SOFA_EFFORT"] = run.ReasoningEffort?.ToString().ToLowerInvariant() ?? "";
        environment["ENABLE_TOOL_SEARCH"] = "false";
        environment["CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC"] = "1";
        if (run.Sandbox == Sandbox.Showcase)
        {
            environment["SOFA_BROWSER"] = "yes";
        }

        if (onASubscription)
        {
            environment["SOFA_CHECK_SIGN_IN"] = "yes";
        }
        else
        {
            environment["ANTHROPIC_API_KEY"] = secrets.ApiKey!;
        }

        return new WorkerContainerSpec(
            ContainerNameOf(run.Id),
            options.Image,
            onASubscription ? new WorkerVolume(runner.WorkerVolume!, WhereClaudeCodeKeepsItsSignIn) : null,
            environment,
            ["sh", "-c", Script, "sofa-run", .. SandboxTools.AllowedIn(run.Sandbox)],
            new Dictionary<string, string> { [RunLabel] = run.Id.ToString() },
            placement.Network);
    }

    public static string BriefFor(
        string brief, IReadOnlyList<SofaTool> tools, IReadOnlyList<Outcome> outcomes, RepositoryToken repositories, string? startsFrom = null,
        Vendor vendor = Vendor.Anthropic) =>
        $"""
        {brief.TrimEnd()}

        {(vendor == Vendor.Anthropic ? "Sofa's tools for this Run are ready to call, with no need to search for them:" : $"Sofa's tools for this Run, on its MCP server `{SofaTools.Server}`:")}
        {string.Join('\n', tools.Select(tool => $"- {tool.AsClaudeCodeNamesIt}: {tool.Purpose}"))}

        The Outcomes this Run's finish takes:
        {string.Join('\n', outcomes.Select(outcome => $"- `{outcome.Name}`: {outcome.Meaning}"))}

        Attach files by their paths in your working directory, {WorkingDirectory}.

        {WhatTheRunMayDoWith(repositories, startsFrom, vendor)}
        """;

    public static string WhatTheRunMayDoWith(RepositoryToken repositories, string? startsFrom = null, Vendor vendor = Vendor.Anthropic) =>
        $"This Run's Repositories, which git reaches over HTTPS with the token Sofa gave it: "
        + string.Join(", ", repositories.Repositories.Select(repository => $"https://github.com/{repository}.git"))
        + (repositories is { Access: RepositoryAccess.PushItsOwnBranch, PushesTo: { } branch }
            ? $". It may push only its own branch, {branch}{AndTheBranchesBeyond(repositories)}: Sofa undoes a push to any other branch and ends the Run."
            : ". It may read them, never push.")
        + $"\n\n{WhereTheClonesAre(repositories, startsFrom, vendor)}";

    private static string AndTheBranchesBeyond(RepositoryToken repositories) =>
        repositories.AlsoPushesTo is { Count: > 0 } beyond
            ? beyond.Count == 1 ? $", and {beyond[0]}" : $", and {string.Join(", ", beyond.SkipLast(1))} and {beyond[^1]}"
            : "";

    public static string WhereTheClonesAre(RepositoryToken repositories, string? startsFrom = null, Vendor vendor = Vendor.Anthropic) =>
        $"Sofa cloned them before the Run started, each into {WorkingDirectory}/<its name>: "
        + string.Join(", ", repositories.Repositories.Select(ClonedAt))
        + (repositories.PushesTo is { } ownBranch
            ? $", with your own branch, {ownBranch}, checked out: as pushed before, or else new from "
              + (startsFrom is null ? "the main branch." : $"the Integration branch {startsFrom}.")
            : repositories.ChecksOut is { } workItemsBranch
            ? $", with the Work Item's branch, {workItemsBranch}, checked out as last pushed, which you read and never change."
            : ", on the main branch.")
        + $" The Run starts in {ClonedAt(repositories.Repositories[0])}."
        + (vendor == Vendor.Anthropic
            ? " Run git there as plain `git <command>`: Claude Code refuses `git -C <path>` and `cd <path> && git`, which could run what a Repository configures."
            : "")
        + " `git branch -r` names the main branch, as `origin/HEAD` points to it.";

    private static string ClonedAt(string repository) => $"{WorkingDirectory}/{repository[(repository.IndexOf('/') + 1)..]}";

    public static IReadOnlyList<string> ReplacingTheRepositoryToken() =>
    [
        "sh", "-c",
        $"""
        set -eu
        umask 077
        {KeepingTheRepositoryToken(FreshRepositoryToken)}
        """,
    ];

    public static IReadOnlyList<string> CopyingOutAttachment(string path, long mostBytes) =>
    [
        "sh", "-c",
        $$"""
        cd {{WorkingDirectory}} || exit {{NoSuchAttachment}}
        found=$(realpath -e -- "$1" 2>/dev/null) || exit {{NoSuchAttachment}}
        case "$found" in {{WorkingDirectory}}/*) ;; *) exit {{AttachmentOutsideTheWorkingDirectory}} ;; esac
        [ -f "$found" ] || exit {{NoSuchAttachment}}
        exec head -c {{mostBytes + 1}} -- "$found"
        """,
        "sofa-attachment",
        path,
    ];
}
