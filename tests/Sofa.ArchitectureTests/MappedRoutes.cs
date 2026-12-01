using Mono.Cecil;
using Mono.Cecil.Cil;
using IlCode = Mono.Cecil.Cil.Code;

namespace Sofa.ArchitectureTests;

public static class MappedRoutes
{
    private const string RouteBuilderExtensions = "EndpointRouteBuilderExtensions";
    private const string Grouping = "MapGroup";
    private const string ByMethods = "MapMethods";
    private const string HttpMethods = "HttpMethods";

    private static readonly Dictionary<string, string> MethodOf = new()
    {
        ["MapGet"] = "GET",
        ["MapPost"] = "POST",
        ["MapPut"] = "PUT",
        ["MapPatch"] = "PATCH",
        ["MapDelete"] = "DELETE",
    };

    public static IReadOnlyList<MappedRoute> In(Codebase codebase) =>
    [
        .. codebase.Types
            .SelectMany(type => type.Methods)
            .Where(method => method.HasBody)
            .SelectMany(method => In(method.Body.Instructions)
                .Select(mapped => new MappedRoute(
                    Codebase.Outermost(method.DeclaringType), codebase.ServiceOf(method.DeclaringType), mapped.Method, mapped.Pattern,
                    method, mapped.CallAt, mapped.ReceiverAt))),
    ];

    private static IEnumerable<(string Method, string Pattern, int CallAt, int ReceiverAt)> In(IList<Instruction> instructions)
    {
        var groupsInLocals = new Dictionary<int, string>();
        var groupsMadeAt = new Dictionary<Instruction, string>();
        for (var index = 0; index < instructions.Count; index++)
        {
            if (instructions[index].Operand is not MethodReference { DeclaringType.Name: RouteBuilderExtensions } called
                || PatternBefore(instructions, index) is not { } patternAt)
            {
                continue;
            }

            var pattern = Joined(PrefixOf(instructions, patternAt - 1, groupsInLocals, groupsMadeAt), (string)instructions[patternAt].Operand);
            if (called.Name == Grouping)
            {
                groupsMadeAt[instructions[index]] = pattern;
                if (index + 1 < instructions.Count && LocalStoredBy(instructions[index + 1]) is { } local)
                {
                    groupsInLocals[local] = pattern;
                }
            }
            else if (called.Name == ByMethods)
            {
                foreach (var method in MethodsBetween(instructions, patternAt, index))
                {
                    yield return (method, pattern, index, patternAt - 1);
                }
            }
            else if (MethodOf.TryGetValue(called.Name, out var method))
            {
                yield return (method, pattern, index, patternAt - 1);
            }
        }
    }

    private static int? PatternBefore(IList<Instruction> instructions, int call)
    {
        for (var index = call - 1; index >= 0; index--)
        {
            if (instructions[index].OpCode == OpCodes.Ldstr && ((string)instructions[index].Operand).StartsWith('/'))
            {
                return index;
            }
        }

        return null;
    }

    private static string PrefixOf(
        IList<Instruction> instructions, int receiverAt, Dictionary<int, string> groupsInLocals, Dictionary<Instruction, string> groupsMadeAt)
    {
        if (receiverAt < 0)
        {
            return "";
        }

        var receiver = instructions[receiverAt];
        return groupsMadeAt.TryGetValue(receiver, out var made) ? made
            : LocalLoadedBy(receiver) is { } local && groupsInLocals.TryGetValue(local, out var kept) ? kept
            : "";
    }

    private static IEnumerable<string> MethodsBetween(IList<Instruction> instructions, int patternAt, int call) =>
        instructions.Skip(patternAt + 1).Take(call - patternAt - 1)
            .Select(instruction => instruction.Operand switch
            {
                FieldReference { DeclaringType.Name: HttpMethods } field => field.Name.ToUpperInvariant(),
                string literal when instruction.OpCode == OpCodes.Ldstr => literal.ToUpperInvariant(),
                _ => null,
            })
            .OfType<string>();

    private static string Joined(string prefix, string pattern) =>
        prefix.Length == 0 ? pattern
        : pattern == "/" ? prefix
        : prefix.TrimEnd('/') + pattern;

    private static int? LocalStoredBy(Instruction instruction) => instruction.OpCode.Code switch
    {
        IlCode.Stloc_0 => 0,
        IlCode.Stloc_1 => 1,
        IlCode.Stloc_2 => 2,
        IlCode.Stloc_3 => 3,
        IlCode.Stloc_S or IlCode.Stloc => ((VariableDefinition)instruction.Operand).Index,
        _ => null,
    };

    private static int? LocalLoadedBy(Instruction instruction) => instruction.OpCode.Code switch
    {
        IlCode.Ldloc_0 => 0,
        IlCode.Ldloc_1 => 1,
        IlCode.Ldloc_2 => 2,
        IlCode.Ldloc_3 => 3,
        IlCode.Ldloc_S or IlCode.Ldloc => ((VariableDefinition)instruction.Operand).Index,
        _ => null,
    };
}
