using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public static class GatewaysDecidingThings
{
    private const string DecisionsSuffix = "Rules";
    private const string DataContext = "DbContext";
    private const string SofasNamespace = "Sofa.";

    public static IReadOnlyList<string> In(Codebase codebase)
    {
        var gatewayTypes = codebase.Types.Where(type => Gateways.Both.Contains(codebase.ServiceOf(type))).ToList();
        return
        [
            .. gatewayTypes
                .Where(IsADbContext)
                .Select(type => $"{type.FullName} is a {DataContext}"),
            .. gatewayTypes
                .SelectMany(type => TypeUses.Of(type)
                    .Where(used => used.Name.EndsWith(DecisionsSuffix, StringComparison.Ordinal)
                        && used.Namespace.StartsWith(SofasNamespace, StringComparison.Ordinal)
                        && used.FullName != type.FullName)
                    .Select(used => $"{Codebase.Outermost(type).FullName} uses {used.FullName}"))
                .Distinct()
                .Order(StringComparer.Ordinal),
        ];
    }

    private static bool IsADbContext(TypeDefinition type) =>
        type.BaseType is { } baseType
        && (baseType.Name == DataContext || (Resolved(baseType) is { } resolved && IsADbContext(resolved)));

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
