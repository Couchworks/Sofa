namespace Sofa.Conventions;

public static class ConventionalTypes
{
    public static readonly string[] All = ["feat", "fix", "refactor", "test", "docs", "ci", "build", "chore"];

    public static string Alternatives => string.Join('|', All);

    public static string Named => string.Join(", ", All);
}
