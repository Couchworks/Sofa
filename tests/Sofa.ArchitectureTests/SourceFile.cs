namespace Sofa.ArchitectureTests;

public sealed record SourceFile(string Service, string Path, string Text)
{
    private static readonly HashSet<string> Built = ["bin", "obj"];

    public string Name => System.IO.Path.GetFileName(Path);

    public IReadOnlyList<string> Folders => Path.Split('/')[..^1];

    public static IReadOnlyList<SourceFile> Under(string directory) =>
    [
        .. Directory.GetDirectories(directory).Where(folder => !Built.Contains(System.IO.Path.GetFileName(folder))).SelectMany(folder =>
            Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Select(file => System.IO.Path.GetRelativePath(folder, file).Replace(System.IO.Path.DirectorySeparatorChar, '/'))
                .Where(path => !path.Split('/').Any(Built.Contains))
                .Select(path => new SourceFile(ServiceOf(folder), path, File.ReadAllText(System.IO.Path.Combine(folder, path))))),
    ];

    private static string ServiceOf(string folder) =>
        System.IO.Path.GetFileName(folder) is var name && name.StartsWith("Sofa.", StringComparison.Ordinal) ? name["Sofa.".Length..] : name;
}
