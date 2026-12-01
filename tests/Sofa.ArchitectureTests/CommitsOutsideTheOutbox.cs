using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Sofa.ArchitectureTests;

public static class CommitsOutsideTheOutbox
{
    private const string Saving = "SaveChangesAsync";
    private const string SavingThroughTheOutbox = "SaveChangesAndFlushMessagesAsync";
    private const string WolverinesNamespace = "Wolverine";

    private static readonly HashSet<string> Sending = ["PublishAsync", "SendAsync"];
    private static readonly string[] CommittedByWolverine = ["Handler", "Endpoints"];

    public static IReadOnlyList<string> In(Codebase codebase) =>
    [
        .. codebase.Types
            .Where(type => CommittedByWolverine.Any(suffix => Codebase.Outermost(type).Name.EndsWith(suffix, StringComparison.Ordinal)))
            .SelectMany(type => type.Methods)
            .Where(method => method.HasBody)
            .SelectMany(method => CallsOutsideTheOutbox(method.Body.Instructions)
                .Select(called => $"{Codebase.Outermost(method.DeclaringType).FullName} calls {called}"))
            .Distinct()
            .Order(StringComparer.Ordinal),
    ];

    private static IEnumerable<string> CallsOutsideTheOutbox(IEnumerable<Instruction> instructions)
    {
        var called = instructions.Select(instruction => instruction.Operand).OfType<MethodReference>().ToList();
        var savesThroughTheOutbox = called.Any(method => method.Name == SavingThroughTheOutbox);
        return called
            .Where(method => method.Name == Saving
                || (!savesThroughTheOutbox && Sending.Contains(method.Name) && method.DeclaringType.Namespace == WolverinesNamespace))
            .Select(method => method.Name);
    }
}
