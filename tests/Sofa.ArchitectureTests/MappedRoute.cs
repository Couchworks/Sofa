using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public sealed record MappedRoute(TypeDefinition MappedBy, string Service, string Method, string Pattern, MethodDefinition MappedIn, int CallAt, int ReceiverAt)
{
    public string Key => $"{Service} {Method} {Pattern}";

    public bool IsDiagnostic => Pattern == DiagnosticsFolder.Route || Pattern.StartsWith(DiagnosticsFolder.Route + "/", StringComparison.Ordinal);
}
