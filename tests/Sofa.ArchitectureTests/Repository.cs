namespace Sofa.ArchitectureTests;

public static class Repository
{
    public static string Root { get; } = FindRoot(new DirectoryInfo(AppContext.BaseDirectory));

    public static string Services => Path.Combine(Root, "src");

    public static string Tests => Path.Combine(Root, "tests");

    public static string ArchitectureTests => Path.Combine(Tests, "Sofa.ArchitectureTests");

    public static string Planted => Path.Combine(Tests, "Sofa.ArchitectureTests.Planted");

    public static string PlantedProjects => Path.Combine(Planted, "Projects");

    private static string FindRoot(DirectoryInfo? directory) =>
        directory is null ? throw new InvalidOperationException("No Sofa.slnx above the tests' output.")
        : File.Exists(Path.Combine(directory.FullName, "Sofa.slnx")) ? directory.FullName
        : FindRoot(directory.Parent);
}
