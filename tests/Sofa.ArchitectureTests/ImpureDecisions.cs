using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public static class ImpureDecisions
{
    private const string Decisions = "Rules";
    private const string DataContext = "DbContext";
    private const string DataSet = "DbSet`1";
    private const string AsyncStateMachine = "System.Runtime.CompilerServices.AsyncStateMachineAttribute";

    private static readonly string[] OutsideNamespaces = ["Microsoft.EntityFrameworkCore", "Wolverine", "Microsoft.Extensions.Logging"];
    private static readonly HashSet<string> OutsideTypes = ["System.Net.Http.HttpClient", "System.TimeProvider"];

    public static IReadOnlyList<string> In(Codebase codebase)
    {
        var serviceTypes = codebase.ServiceTypes.ToList();
        var entities = serviceTypes
            .Where(type => Inheritance.From(type, DataContext))
            .SelectMany(context => context.Properties)
            .Select(property => property.PropertyType)
            .OfType<GenericInstanceType>()
            .Where(set => set.ElementType.Name == DataSet)
            .Select(set => set.GenericArguments[0].FullName)
            .ToHashSet();
        return
        [
            .. serviceTypes
                .Where(type => type.Name.EndsWith(Decisions, StringComparison.Ordinal) || entities.Contains(type.FullName))
                .SelectMany(Codebase.WithNested)
                .SelectMany(Impurities)
                .Distinct()
                .Order(StringComparer.Ordinal),
        ];
    }

    private static IEnumerable<string> Impurities(TypeDefinition type)
    {
        var decider = Codebase.Outermost(type).FullName;
        foreach (var used in TypeUses.Of(type).Where(IsOutsideAPureType))
        {
            yield return $"{decider} uses {used.FullName}";
        }

        foreach (var method in type.Methods.Where(IsAsync))
        {
            yield return $"{decider} has async {method.Name}";
        }
    }

    private static bool IsOutsideAPureType(TypeReference type) =>
        OutsideTypes.Contains(type.FullName)
        || OutsideNamespaces.Any(outside => type.Namespace == outside || type.Namespace.StartsWith(outside + ".", StringComparison.Ordinal));

    private static bool IsAsync(MethodDefinition method) =>
        method.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == AsyncStateMachine)
        || method.ReturnType.Namespace == "System.Threading.Tasks";
}
