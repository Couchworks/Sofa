namespace Sofa.ArchitectureTests;

public sealed record SourceFile(string Service, string Text)
{
    private static readonly HashSet<string> Built = ["bin", "obj"];

    public static IReadOnlyList<SourceFile> Under(string directory) =>
    [
        .. Directory.GetDirectories(directory).Where(folder => !Built.Contains(Path.GetFileName(folder))).SelectMany(folder =>
            Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Where(file => !Path.GetRelativePath(folder, file).Split(Path.DirectorySeparatorChar).Any(Built.Contains))
                .Select(file => new SourceFile(ServiceOf(folder), File.ReadAllText(file)))),
    ];

    private static string ServiceOf(string folder) =>
        Path.GetFileName(folder) is var name && name.StartsWith("Sofa.", StringComparison.Ordinal) ? name["Sofa.".Length..] : name;
}
