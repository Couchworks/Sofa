using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public static class CallsBetweenHandlersAndEndpoints
{
    private const string SofasNamespace = "Sofa.";

    private static readonly string[] Suffixes = ["Handler", "Endpoints"];

    public static IReadOnlyList<string> In(Codebase codebase) =>
    [
        .. codebase.Types
            .Where(type => IsAHandlerOrEndpoints(Codebase.Outermost(type)))
            .SelectMany(type => type.Methods)
            .Where(method => method.HasBody)
            .SelectMany(method => method.Body.Instructions
                .Select(instruction => instruction.Operand switch
                {
                    MethodReference called => called.DeclaringType,
                    FieldReference read => read.DeclaringType,
                    _ => null,
                })
                .OfType<TypeReference>()
                .Select(OutermostOf)
                .Where(used => IsAHandlerOrEndpoints(used)
                    && used.Namespace.StartsWith(SofasNamespace, StringComparison.Ordinal)
                    && used.FullName != Codebase.Outermost(method.DeclaringType).FullName)
                .Select(used => $"{Codebase.Outermost(method.DeclaringType).FullName} uses {used.FullName}"))
            .Distinct()
            .Order(StringComparer.Ordinal),
    ];

    private static bool IsAHandlerOrEndpoints(TypeReference type) =>
        Suffixes.Any(suffix => type.Name.EndsWith(suffix, StringComparison.Ordinal));

    private static TypeReference OutermostOf(TypeReference type) =>
        type is GenericInstanceType generic ? OutermostOf(generic.ElementType)
        : type.DeclaringType is { } declaring ? OutermostOf(declaring)
        : type;
}
