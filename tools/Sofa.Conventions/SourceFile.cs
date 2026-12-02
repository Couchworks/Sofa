namespace Sofa.Conventions;

public sealed record SourceFile(string Path, string Text)
{
    private static readonly string[] Built = ["bin", "obj", "node_modules"];
    private static readonly string[] Generated = ["/Migrations/", "/components/ui/", "/api/schema.d.ts"];

    public int NonBlankLines => Text.Split('\n').Count(line => !string.IsNullOrWhiteSpace(line));

    public static IReadOnlyList<SourceFile> Under(IEnumerable<string> roots, params string[] extensions) =>
    [
        .. roots.SelectMany(root => Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            .Where(path => extensions.Contains(System.IO.Path.GetExtension(path)))
            .Select(path => path.Replace(System.IO.Path.DirectorySeparatorChar, '/'))
            .Where(path => !path.Split('/').Any(Built.Contains) && !Generated.Any(path.Contains))
            .Order(StringComparer.Ordinal)
            .Select(path => new SourceFile(path, File.ReadAllText(path))),
    ];
}
