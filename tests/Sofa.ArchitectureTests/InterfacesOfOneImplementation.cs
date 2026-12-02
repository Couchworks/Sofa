using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public static class InterfacesOfOneImplementation
{
    private const string SofasNamespace = "Sofa.";
    private const int AtLeast = 2;

    public static IReadOnlyList<string> In(Codebase codebase)
    {
        var types = codebase.Types.Concat(codebase.UnitTestTypes).Concat(codebase.IntegrationTestTypes).ToList();
        return
        [
            .. codebase.Types
                .Where(type => type.IsInterface && Codebase.OutermostNamespaceOf(type).StartsWith(SofasNamespace, StringComparison.Ordinal))
                .Select(seam => (Seam: seam, Implementations: types.Count(type => Implements(type, seam))))
                .Where(seam => seam.Implementations < AtLeast)
                .Select(seam => $"{seam.Seam.FullName} has {seam.Implementations} implementation(s), not {AtLeast}")
                .Order(StringComparer.Ordinal),
        ];
    }

    private static bool Implements(TypeDefinition type, TypeDefinition seam) =>
        !type.IsInterface && type.Interfaces.Any(implemented => implemented.InterfaceType.FullName == seam.FullName);
}
