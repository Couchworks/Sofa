namespace Sofa.Cli;

public static class WorkerContainers
{
    public const string WhereClaudeCodeKeepsItsSignIn = "/claude";

    public static IReadOnlyList<string> ImageCheck(string image) => ["image", "inspect", "--format", "{{.Id}}", image];

    public static IReadOnlyList<string> SignIn(string volume, string image) =>
        ["run", "-it", "--rm", "-v", $"{volume}:{WhereClaudeCodeKeepsItsSignIn}", image, "claude", "auth", "login", "--claudeai"];

    public static IReadOnlyList<string> SignInStatus(string volume, string image) =>
        ["run", "--rm", "-v", $"{volume}:{WhereClaudeCodeKeepsItsSignIn}", image, "claude", "auth", "status", "--json"];
}
