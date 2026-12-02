namespace Sofa.ArchitectureTests;

public static class DataContexts
{
    private const string DataContext = "DbContext";
    private const string DataFolder = "Data";
    private const string DataSuffix = "Db";

    public static IReadOnlyList<string> In(Codebase codebase) =>
    [
        .. codebase.ServiceTypes
            .Where(type => Inheritance.From(type, DataContext))
            .Select(type => (type, expected: $"Sofa.{codebase.ServiceOf(type)}.{DataFolder}.{codebase.ServiceOf(type)}{DataSuffix}"))
            .Where(found => found.type.FullName != found.expected)
            .Select(found => $"{found.type.FullName} is a {DataContext}, not {found.expected}")
            .Order(StringComparer.Ordinal),
    ];
}
