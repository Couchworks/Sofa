using System.Text.RegularExpressions;

namespace Sofa.ArchitectureTests;

public static partial class ServiceFolders
{
    private const string TheOnlyRootFile = "Program.cs";

    public static IReadOnlyList<string> In(Codebase codebase) =>
    [
        .. codebase.ServiceSources
            .SelectMany(OffItsFolder)
            .Order(StringComparer.Ordinal),
    ];

    private static IEnumerable<string> OffItsFolder(SourceFile source)
    {
        var where = $"{source.Service}/{source.Path}";
        if (source.Folders.Count == 0)
        {
            if (source.Name != TheOnlyRootFile)
            {
                yield return $"{where} sits at the service's root";
            }

            yield break;
        }

        var expected = string.Join('.', ["Sofa", source.Service, .. source.Folders]);
        var declared = DeclaredNamespace().Matches(source.Text).Select(match => match.Groups[1].Value).ToList();
        if (declared.Count == 0)
        {
            yield return $"{where} declares no namespace, not {expected}";
        }

        foreach (var other in declared.Where(name => name != expected))
        {
            yield return $"{where} declares namespace {other}, not {expected}";
        }
    }

    [GeneratedRegex(@"^namespace\s+([\w.]+)", RegexOptions.Multiline)]
    private static partial Regex DeclaredNamespace();
}
