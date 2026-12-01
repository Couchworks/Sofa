using Mono.Cecil;
using Mono.Cecil.Cil;
using IlCode = Mono.Cecil.Cil.Code;

namespace Sofa.ArchitectureTests;

public static class AccessPolicies
{
    private const string AccessFolder = ".Access";
    private const string RouteGroup = "RouteGroupBuilder";

    private static readonly HashSet<string> Policies = ["RequireAuthorization", "AllowAnonymous"];

    public static IReadOnlyList<string> MissingIn(Codebase codebase)
    {
        var gatewayMethods = codebase.Types
            .Where(type => codebase.ServiceOf(type) == Gateways.App)
            .SelectMany(type => type.Methods)
            .Where(method => method.HasBody)
            .ToList();
        return
        [
            .. MappedRoutes.In(codebase)
                .Where(route => route.Service == Gateways.App
                    && !AppliesAPolicy(route)
                    && !(IsMappedOnItsGroup(route) && IsCalledOnlyOnAccessGroups(route.MappedIn, gatewayMethods)))
                .Select(route => $"{route.MappedBy.FullName} maps {route.Method} {route.Pattern} with no access policy")
                .Distinct()
                .Order(StringComparer.Ordinal),
        ];
    }

    private static bool AppliesAPolicy(MappedRoute route) =>
        route.MappedIn.Body.Instructions
            .Skip(route.CallAt + 1)
            .TakeWhile(instruction => !EndsTheStatement(instruction))
            .Any(instruction => instruction.Operand is MethodReference called && Policies.Contains(called.Name));

    private static bool EndsTheStatement(Instruction instruction) =>
        instruction.OpCode.Code is IlCode.Pop or IlCode.Ret
        || instruction.OpCode.Name.StartsWith("stloc", StringComparison.Ordinal);

    private static bool IsMappedOnItsGroup(MappedRoute route) =>
        IsGroupMapping(route.MappedIn)
        && route.ReceiverAt >= 0
        && route.MappedIn.Body.Instructions[route.ReceiverAt].OpCode.Code is IlCode.Ldarg_0;

    private static bool IsCalledOnlyOnAccessGroups(MethodDefinition mapping, IReadOnlyList<MethodDefinition> gatewayMethods)
    {
        var receivers = gatewayMethods
            .SelectMany(caller => caller.Body.Instructions
                .Select((instruction, index) => (instruction, index, caller))
                .Where(call => call.instruction.Operand is MethodReference called && called.FullName == mapping.FullName))
            .Select(call => call.index > 0 ? call.caller.Body.Instructions[call.index - 1] : null)
            .ToList();
        return receivers.Count > 0 && receivers.All(receiver => IsAnAccessGroup(receiver, gatewayMethods));
    }

    private static bool IsAnAccessGroup(Instruction? receiver, IReadOnlyList<MethodDefinition> gatewayMethods) =>
        receiver?.Operand is MethodReference made
        && (Codebase.OutermostNamespaceOf(made.DeclaringType).EndsWith(AccessFolder, StringComparison.Ordinal)
            || (made.Resolve() is { } chained && IsGroupMapping(chained) && IsAnAccessGroup(receiver.Previous, gatewayMethods)));

    private static bool IsGroupMapping(MethodDefinition method) =>
        method.Parameters is [{ ParameterType.Name: RouteGroup }] && method.ReturnType.Name == RouteGroup;
}
