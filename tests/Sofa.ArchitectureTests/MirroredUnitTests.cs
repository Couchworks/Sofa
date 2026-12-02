using System.Text.RegularExpressions;

namespace Sofa.ArchitectureTests;

public static partial class MirroredUnitTests
{
    private const string SharedFakes = "Fakes";
    private const string TestsNamespace = "Sofa.UnitTests";

    public static IReadOnlyList<string> In(Codebase codebase)
    {
        var folders = codebase.Sources.Select(source => string.Join('/', [source.Service, .. source.Folders])).ToHashSet();
        return
        [
            .. codebase.UnitTestSources
                .Where(source => source.Folders is not [SharedFakes, ..])
                .SelectMany(source => OffTheSourcesFolders(source, folders))
                .Order(StringComparer.Ordinal),
        ];
    }

    private static IEnumerable<string> OffTheSourcesFolders(SourceFile source, IReadOnlySet<string> folders)
    {
        var where = $"{source.Service}/{source.Path}";
        if (source.Folders.Count == 0)
        {
            yield return $"{where} sits at the tests' root";
            yield break;
        }

        var mirrored = string.Join('/', source.Folders);
        if (!folders.Contains(mirrored))
        {
            yield return $"{where} mirrors no source folder {mirrored}";
        }

        var expected = string.Join('.', [TestsNamespace, .. source.Folders]);
        foreach (var other in DeclaredNamespace().Matches(source.Text).Select(match => match.Groups[1].Value).Where(name => name != expected))
        {
            yield return $"{where} declares namespace {other}, not {expected}";
        }
    }

    [GeneratedRegex(@"^namespace\s+([\w.]+)", RegexOptions.Multiline)]
    private static partial Regex DeclaredNamespace();
}
