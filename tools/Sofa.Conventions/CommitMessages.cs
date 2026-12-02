using System.Text.RegularExpressions;

namespace Sofa.Conventions;

public static class CommitMessages
{
    private const int ShortSha = 7;

    private static readonly Regex Conventional = new($@"^(?:{ConventionalTypes.Alternatives})(?:\([a-z0-9-]+\))?!?: \S");

    private static readonly Regex AiAttribution = new(
        @"^\s*co-authored-by:|generated (?:with|by) .*(?:claude|copilot|chatgpt|gpt|\bai\b)|noreply@anthropic\.com|🤖",
        RegexOptions.IgnoreCase);

    public static IReadOnlyList<Finding> In(string log) =>
    [
        .. log.Split('\0')
            .Select(commit => commit.Trim('\n', '\r'))
            .Where(commit => commit.Length > 0)
            .SelectMany(Broken),
    ];

    private static IEnumerable<Finding> Broken(string commit)
    {
        var lines = commit.Split('\n').Select(line => line.TrimEnd('\r')).ToList();
        var sha = lines[0][..Math.Min(ShortSha, lines[0].Length)];
        var subject = lines.Skip(1).FirstOrDefault() ?? "";
        if (!Conventional.IsMatch(subject))
        {
            yield return new Finding(Level.Error, null, 0, $"Commit {sha} isn't a Conventional Commit of {ConventionalTypes.Named}: {subject}");
        }

        foreach (var line in lines.Skip(1).Where(line => AiAttribution.IsMatch(line)))
        {
            yield return new Finding(Level.Error, null, 0, $"Commit {sha} carries an AI attribution line: {line.Trim()}");
        }
    }
}
