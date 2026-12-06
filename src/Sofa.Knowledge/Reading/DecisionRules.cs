using System.Globalization;
using System.Text.RegularExpressions;
using Sofa.Contracts.Knowledge;

namespace Sofa.Knowledge.Reading;

public static partial class DecisionRules
{
    private const string Markdown = ".md";
    private const string Heading = "# ";
    private const string SupersededBy = "Superseded by ";

    public static int? NumberOf(string name) =>
        NumberedFile().Match(name) is { Success: true } numbered ? int.Parse(numbered.Groups[1].Value, CultureInfo.InvariantCulture) : null;

    public static string TitleOf(string name, string text) =>
        LinesOf(text).FirstOrDefault(line => line.StartsWith(Heading, StringComparison.Ordinal)) is { } heading
            ? heading[Heading.Length..].Trim()
            : name[..^Markdown.Length];

    public static bool IsSuperseded(string text) =>
        LinesOf(text).Any(line => line.StartsWith(SupersededBy, StringComparison.Ordinal));

    public static IReadOnlyList<DecisionSummary> Summaries(string folder, IEnumerable<DecisionFile> files) =>
    [
        .. files
            .Select(file => (File: file, Number: NumberOf(file.Name)))
            .Where(numbered => numbered.Number is not null)
            .OrderBy(numbered => numbered.Number)
            .Select(numbered => new DecisionSummary(numbered.Number!.Value, TitleOf(numbered.File.Name, numbered.File.Text),
                IsSuperseded(numbered.File.Text), $"{folder}{numbered.File.Name}")),
    ];

    private static IEnumerable<string> LinesOf(string text) => text.Split('\n').Select(line => line.Trim());

    [GeneratedRegex(@"^(\d{4,})-[^/]+\.md$", RegexOptions.IgnoreCase)]
    private static partial Regex NumberedFile();
}
