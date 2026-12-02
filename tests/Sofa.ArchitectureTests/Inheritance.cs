using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public static class Inheritance
{
    public static bool From(TypeDefinition type, string baseName) =>
        type.BaseType is { } baseType
        && (baseType.Name == baseName || (Resolved(baseType) is { } resolved && From(resolved, baseName)));

    private static TypeDefinition? Resolved(TypeReference type)
    {
        try
        {
            return type.Resolve();
        }
        catch (AssemblyResolutionException)
        {
            return null;
        }
    }
}
