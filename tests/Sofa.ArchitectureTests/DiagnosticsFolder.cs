using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public static class DiagnosticsFolder
{
    public const string Route = "/diagnostics";
    public const string Mapping = "MapDiagnostics";

    public static bool Holds(TypeReference type) => Codebase.OutermostNamespaceOf(type).EndsWith(".Diagnostics", StringComparison.Ordinal);
}
