using System.Globalization;
using System.Text.RegularExpressions;
using Sofa.Contracts.Knowledge;

namespace Sofa.Knowledge.Publishing;

public static partial class DecisionWritingRules
{
    private const string Heading = "# ";
    private const string SupersededBy = "Superseded by ADR ";

    public static string SlugOf(string title) =>
        NotALetterOrDigit().Replace(title.ToLowerInvariant().Replace("'", "", StringComparison.Ordinal).Replace("’", "", StringComparison.Ordinal), "-")
            .Trim('-');

    public static string PathOf(string folder, int number, ProposedDecision decision) =>
        $"{folder}{number.ToString("D4", CultureInfo.InvariantCulture)}-{SlugOf(decision.Title)}.md";

    public static string TextOf(ProposedDecision decision) =>
        $"""
        # {decision.Title.Trim()}

        {Plain(decision.Context)}

        {Plain(decision.Decision)}

        ## Considered Options

        {Plain(decision.ConsideredOptions)}

        ## Consequences

        {Plain(decision.Consequences)}

        """.ReplaceLineEndings("\n");

    public static string Superseded(string text, int by)
    {
        var line = $"{SupersededBy}{by.ToString("D4", CultureInfo.InvariantCulture)}.";
        var lines = text.ReplaceLineEndings("\n").Split('\n').ToList();
        var said = lines.FindIndex(l => l.Trim().StartsWith(SupersededBy, StringComparison.Ordinal));
        if (said >= 0)
        {
            lines[said] = line;
            return string.Join('\n', lines);
        }

        var heading = lines.FindIndex(l => l.TrimStart().StartsWith(Heading, StringComparison.Ordinal));
        if (heading < 0)
        {
            return $"{line}\n\n{string.Join('\n', lines)}";
        }

        lines.InsertRange(heading + 1, ["", line]);
        return string.Join('\n', lines);
    }

    private static string Plain(string markdown) => markdown.ReplaceLineEndings("\n").Trim();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotALetterOrDigit();
}
