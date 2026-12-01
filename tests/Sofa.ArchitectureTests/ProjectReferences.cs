using System.Xml.Linq;

namespace Sofa.ArchitectureTests;

public static class ProjectReferences
{
    private const string AppHost = "Sofa.AppHost";

    private static readonly HashSet<string> MayBeReferenced = ["Sofa.Contracts", "Sofa.ServiceDefaults", "Sofa.GitHub"];

    public static IReadOnlyList<string> BrokenIn(string projectsDirectory) =>
    [
        .. Directory.GetFiles(projectsDirectory, "*.csproj", SearchOption.AllDirectories)
            .Where(project => Path.GetFileNameWithoutExtension(project) != AppHost)
            .Order(StringComparer.Ordinal)
            .SelectMany(project => ReferencesOf(project)
                .Where(referenced => !MayBeReferenced.Contains(referenced))
                .Select(referenced => $"{Path.GetFileNameWithoutExtension(project)} references {referenced}")),
    ];

    private static IEnumerable<string> ReferencesOf(string project) =>
        XDocument.Load(project).Descendants("ProjectReference")
            .Select(reference => Path.GetFileNameWithoutExtension(reference.Attribute("Include")!.Value.Replace('\\', '/')));
}
