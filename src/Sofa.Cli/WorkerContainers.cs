using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;

namespace Sofa.Cli;

public static class WorkerContainers
{
    public const string WhereClaudeCodeKeepsItsSignIn = "/claude";
    public const string WhereCodexKeepsItsSignIn = "/codex";

    public static IReadOnlyList<string> ImageCheck(string image) => ["image", "inspect", "--format", "{{.Id}}", image];

    public static IReadOnlyList<string> SignIn(string volume, string image, Vendor vendor) => vendor switch
    {
        Vendor.OpenAI => ["run", "-it", "--rm", "-v", $"{volume}:{WhereCodexKeepsItsSignIn}", image, "codex", "login", "--device-auth"],
        _ => ["run", "-it", "--rm", "-v", $"{volume}:{WhereClaudeCodeKeepsItsSignIn}", image, "claude", "auth", "login", "--claudeai"],
    };

    public static IReadOnlyList<string> SignInStatus(string volume, string image, Vendor vendor) => vendor switch
    {
        Vendor.OpenAI => ["run", "--rm", "-v", $"{volume}:{WhereCodexKeepsItsSignIn}", image, "sh", "-c", CodexLoginStatus.Script],
        _ => ["run", "--rm", "-v", $"{volume}:{WhereClaudeCodeKeepsItsSignIn}", image, "claude", "auth", "status", "--json"],
    };
}
