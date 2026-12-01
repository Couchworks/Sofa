using System.Text.RegularExpressions;
using Mono.Cecil.Cil;

namespace Sofa.ArchitectureTests;

public static class LiteralSchemas
{
    private const string ServicesType = "Sofa.Contracts.SofaServices";

    public static IReadOnlyList<string> In(Codebase codebase)
    {
        var schemas = codebase.ConstantsOf(ServicesType).Values.Select(service => service.Replace('-', '_'));
        var namingASchema = new Regex($@"\b(?:from|join|into|update|table)\s+(?:{string.Join('|', schemas)})\.\w+");
        return
        [
            .. codebase.Types
                .Where(type => !Codebase.Outermost(type).Namespace.EndsWith(".Migrations", StringComparison.Ordinal))
                .SelectMany(type => type.Methods)
                .Where(method => method.HasBody)
                .SelectMany(method => method.Body.Instructions
                    .Where(instruction => instruction.OpCode == OpCodes.Ldstr && namingASchema.IsMatch((string)instruction.Operand))
                    .Select(instruction => $"{Codebase.Outermost(method.DeclaringType).FullName} names {namingASchema.Match((string)instruction.Operand).Value}"))
                .Distinct()
                .Order(StringComparer.Ordinal),
        ];
    }
}
