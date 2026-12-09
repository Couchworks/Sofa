using Sofa.Contracts.AgentGateway;
using Sofa.Contracts.Flow;

namespace Sofa.Execution.Workers;

public static class SandboxTools
{
    private static readonly string[] Reading =
    [
        "Read", "Glob", "Grep",
        "Bash(git clone:*)", "Bash(git fetch:*)", "Bash(git pull:*)", "Bash(git status:*)", "Bash(git log:*)",
        "Bash(git show:*)", "Bash(git diff:*)", "Bash(git branch:*)", "Bash(git checkout:*)", "Bash(git switch:*)",
        "Bash(which:*)", "Bash(sleep:*)",
    ];

    private static readonly string[] ChangingItsOwnBranch =
    [
        "Edit", "Write",
        "Bash(git add:*)", "Bash(git commit:*)", "Bash(git push:*)", "Bash(git restore:*)", "Bash(git rm:*)",
        "Bash(git mv:*)", "Bash(git stash:*)", "Bash(git merge:*)", "Bash(git rebase:*)", "Bash(git reset:*)",
        "Bash(gh pr create:*)", "Bash(gh pr view:*)", "Bash(gh pr list:*)", "Bash(gh pr edit:*)",
    ];

    private static readonly string[] Screenshotting = ["Bash(playwright screenshot:*)"];

    private static readonly string[] InstallingBuildingAndStarting =
    [
        "Bash(npm run:*)", "Bash(npm start:*)", "Bash(npm test:*)", "Bash(node:*)",
        "Bash(npm ci:*)", "Bash(npm install:*)",
        "Bash(dotnet restore:*)", "Bash(dotnet build:*)", "Bash(dotnet test:*)", "Bash(dotnet run:*)",
        "Bash(npx:*)",
        "Bash(curl -s http://localhost:*)", "Bash(curl -s http://127.0.0.1:*)", "Bash(curl http://localhost:*)", "Bash(curl http://127.0.0.1:*)",
        "Bash(curl -s localhost:*)", "Bash(curl -s 127.0.0.1:*)", "Bash(curl localhost:*)", "Bash(curl 127.0.0.1:*)",
    ];

    private static readonly string[] ReadingItsPullRequest = ["Bash(gh pr view:*)", "Bash(gh pr diff:*)"];

    public static readonly IReadOnlyList<string> BrowserToolsThatRunNoCode =
        [.. new[] { "navigate", "click", "type", "press_key", "wait_for", "snapshot", "take_screenshot" }.Select(tool => $"browser_{tool}")];

    public static readonly IReadOnlyList<string> BrowsingThePreview =
        [.. BrowserToolsThatRunNoCode.Select(tool => $"mcp__{WorkerCommand.BrowserServer}__{tool}")];

    public static IReadOnlyList<string> AllowedIn(Sandbox sandbox) =>
    [
        .. SofaTools.AllowedIn(sandbox).Select(tool => tool.AsClaudeCodeNamesIt),
        .. Reading,
        .. sandbox switch
        {
            Sandbox.ReadOnly => [],
            Sandbox.ReadOnlyOnItsBranch => ReadingItsPullRequest,
            Sandbox.OwnBranch => [.. ChangingItsOwnBranch, .. InstallingBuildingAndStarting, .. Screenshotting],
            Sandbox.IntegrationBranch => [.. ChangingItsOwnBranch, .. InstallingBuildingAndStarting],
            Sandbox.Showcase => [.. ReadingItsPullRequest, .. BrowsingThePreview],
            _ => throw new ArgumentOutOfRangeException(nameof(sandbox), sandbox, "Sofa knows no such Sandbox."),
        },
    ];
}
