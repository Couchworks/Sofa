using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Sofa.ArchitectureTests;

public static class WaitsAndDatabaseReads
{
    private const string TheOneWait = "Sofa.IntegrationTests.Eventually";
    private const string TheOneDatabase = "Sofa.IntegrationTests.SofaDatabase";
    private const string Postgres = "Npgsql";
    private const string Tasks = "System.Threading.Tasks.Task";
    private const string Delaying = "Delay";

    public static IReadOnlyList<string> In(Codebase codebase) =>
    [
        .. codebase.IntegrationTestTypes
            .SelectMany(type => Breaks(type).Select(broken => $"{Codebase.Outermost(type).FullName} {broken}"))
            .Distinct()
            .Order(StringComparer.Ordinal),
    ];

    private static IEnumerable<string> Breaks(TypeDefinition type)
    {
        var outermost = Codebase.Outermost(type).FullName;
        if (outermost != TheOneWait && type.Methods.Where(method => method.HasBody).Any(Delays))
        {
            yield return $"waits a fixed {Delaying}";
        }

        if (outermost != TheOneDatabase && TypeUses.Of(type).Any(used => used.Namespace == Postgres))
        {
            yield return $"reads Postgres outside {TheOneDatabase}";
        }
    }

    private static bool Delays(MethodDefinition method) =>
        method.Body.Instructions
            .Select(instruction => instruction.Operand)
            .OfType<MethodReference>()
            .Any(called => called.Name == Delaying && called.DeclaringType.FullName == Tasks);
}
