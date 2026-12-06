using Sofa.Contracts.Knowledge;

namespace Sofa.Knowledge.Publishing;

public static class GlossaryRules
{
    private const string SectionHeading = "### ";

    public static string EntryOf(ProposedTerm term) =>
        $"**{term.Name.Trim()}**:\n{term.Definition.ReplaceLineEndings("\n").Trim()}"
        + (term.Avoid is { Count: > 0 } avoid ? $"\n_Avoid_: {string.Join(", ", avoid.Select(word => word.Trim()))}" : "");

    public static string With(string? glossary, ProposedTerm term)
    {
        var entry = EntryOf(term).Split('\n');
        if (glossary is null)
        {
            return $"{SectionHeading}{term.Section.Trim()}\n\n{EntryOf(term)}\n";
        }

        var lines = glossary.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n').ToList();
        if (term.Redefines is { } redefined && EntryNamed(lines, redefined) is { } at)
        {
            var end = at + 1;
            while (end < lines.Count && lines[end].Trim().Length > 0 && !IsHeading(lines[end]))
            {
                end++;
            }

            lines.RemoveRange(at, end - at);
            lines.InsertRange(at, entry);
        }
        else if (SectionNamed(lines, term.Section) is { } section)
        {
            AddAtTheEndOf(lines, section, entry);
        }
        else
        {
            lines.AddRange(["", $"{SectionHeading}{term.Section.Trim()}", "", .. entry]);
        }

        return string.Join('\n', lines) + "\n";
    }

    private static void AddAtTheEndOf(List<string> lines, int section, string[] entry)
    {
        var level = LevelOf(lines[section]);
        var end = section + 1;
        while (end < lines.Count && !(IsHeading(lines[end]) && LevelOf(lines[end]) <= level))
        {
            end++;
        }

        var last = end;
        while (last > section + 1 && lines[last - 1].Trim().Length == 0)
        {
            last--;
        }

        lines.InsertRange(last, last == end && end < lines.Count ? ["", .. entry, ""] : ["", .. entry]);
    }

    private static int? EntryNamed(List<string> lines, string name)
    {
        var at = lines.FindIndex(line => line.Trim().StartsWith($"**{name.Trim()}**:", StringComparison.OrdinalIgnoreCase));
        return at < 0 ? null : at;
    }

    private static int? SectionNamed(List<string> lines, string section)
    {
        var at = lines.FindIndex(line => IsHeading(line) && line.TrimStart('#').Trim().Equals(section.Trim(), StringComparison.OrdinalIgnoreCase));
        return at < 0 ? null : at;
    }

    private static bool IsHeading(string line) => LevelOf(line) > 0 && line.Length > LevelOf(line) && line[LevelOf(line)] == ' ';

    private static int LevelOf(string line) => line.Length - line.TrimStart('#').Length;
}
