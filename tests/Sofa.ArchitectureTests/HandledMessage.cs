using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public sealed record HandledMessage(string Handler, string Service, TypeReference Message)
{
    private static readonly HashSet<string> HandleMethods = ["Handle", "HandleAsync", "Consume", "ConsumeAsync"];

    public static IEnumerable<HandledMessage> In(Codebase codebase) =>
        codebase.Types
            .Where(type => type.Name.EndsWith("Handler", StringComparison.Ordinal))
            .SelectMany(type => HandlesIn(type)
                .Select(method => new HandledMessage(type.FullName, codebase.ServiceOf(type), method.Parameters[0].ParameterType)));

    public static IEnumerable<MethodDefinition> HandlesIn(TypeDefinition type) =>
        type.Methods.Where(method => method.IsPublic && HandleMethods.Contains(method.Name) && method.Parameters.Count > 0);
}
