using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public static class DiagnosticsMapping
{
    private const string Development = "IsDevelopment";
    private const string Mapping = "Map";

    public static IReadOnlyList<string> In(Codebase codebase) =>
    [
        .. MappedRoutes.In(codebase)
            .Where(route => route.IsDiagnostic && !DiagnosticsFolder.Holds(route.MappedBy))
            .Select(route => $"{route.MappedBy.FullName} maps {route.Method} {route.Pattern} outside Diagnostics/"),
        .. codebase.Types
            .Where(type => !DiagnosticsFolder.Holds(type))
            .SelectMany(type => type.Methods)
            .Where(method => method.HasBody)
            .SelectMany(method => MappingOutsideDevelopmentOrMapDiagnostics(codebase, method)),
    ];

    private static IEnumerable<string> MappingOutsideDevelopmentOrMapDiagnostics(Codebase codebase, MethodDefinition method)
    {
        var mapper = codebase.NameOf(method.DeclaringType);
        var called = method.Body.Instructions.Select(instruction => instruction.Operand).OfType<MethodReference>().ToList();
        var mappings = called.Where(callee => DiagnosticsFolder.Holds(callee.DeclaringType)
            && callee.Name.StartsWith(Mapping, StringComparison.Ordinal)).ToList();
        foreach (var other in mappings.Where(callee => callee.Name != DiagnosticsFolder.Mapping))
        {
            yield return $"{mapper} maps diagnostics by {other.Name}, not {DiagnosticsFolder.Mapping}";
        }

        if (mappings.Any(callee => callee.Name == DiagnosticsFolder.Mapping) && !called.Any(callee => callee.Name == Development))
        {
            yield return $"{mapper} maps diagnostics outside Development";
        }
    }
}
