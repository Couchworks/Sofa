using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public static class TypeSuffixes
{
    private const string Handlers = "Handler";
    private const string Endpoints = "Endpoints";
    private const string Decisions = "Rules";
    private const string WorkOnStart = "OnStart";
    private const string StartupWork = "BackgroundService";
    private const string Mapping = "Map";

    private static readonly string[] StaticKinds = [Handlers, Endpoints, Decisions];

    public static IReadOnlyList<string> In(Codebase codebase) =>
    [
        .. codebase.ServiceTypes
            .SelectMany(Misnamed)
            .Order(StringComparer.Ordinal),
    ];

    private static IEnumerable<string> Misnamed(TypeDefinition type)
    {
        if (!type.Name.EndsWith(Handlers, StringComparison.Ordinal) && HandledMessage.HandlesIn(type).Any())
        {
            yield return $"{type.FullName} has a Handle method but isn't a …{Handlers}";
        }

        if (StaticKinds.Any(kind => type.Name.EndsWith(kind, StringComparison.Ordinal)) && !(type.IsAbstract && type.IsSealed))
        {
            yield return $"{type.FullName} isn't a static class";
        }

        if (type.Name.EndsWith(Endpoints, StringComparison.Ordinal)
            && type.Methods.Count(method => method.IsPublic && method.IsStatic && method.Name.StartsWith(Mapping, StringComparison.Ordinal)) is var maps
            && maps != 1)
        {
            yield return $"{type.FullName} has {maps} {Mapping} methods, not one";
        }

        if (type.Name.EndsWith(WorkOnStart, StringComparison.Ordinal) && !Inheritance.From(type, StartupWork))
        {
            yield return $"{type.FullName} isn't a {StartupWork}";
        }
    }
}
