using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public static class GatewaysWaitingOnNoAnswer
{
    private const string Invoking = "InvokeAsync";
    private const string WolverinesNamespace = "Wolverine";

    public static IReadOnlyList<string> In(Codebase codebase) =>
    [
        .. codebase.Types
            .Where(type => Gateways.Both.Contains(codebase.ServiceOf(type)))
            .SelectMany(type => type.Methods)
            .Where(method => method.HasBody)
            .Where(method => method.Body.Instructions
                .Select(instruction => instruction.Operand)
                .OfType<MethodReference>()
                .Any(called => called.Name == Invoking && called is not GenericInstanceMethod && called.DeclaringType.Namespace == WolverinesNamespace))
            .Select(method => $"{Codebase.Outermost(method.DeclaringType).FullName} waits on {Invoking} for no answer")
            .Distinct()
            .Order(StringComparer.Ordinal),
    ];
}
