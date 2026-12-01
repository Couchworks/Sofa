using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public sealed record PublishedEvent(string Publisher, TypeReference Event, string? Exchange)
{
    public static IEnumerable<PublishedEvent> In(Codebase codebase) =>
        codebase.Types
            .SelectMany(type => type.Methods.Where(method => method.HasBody).Select(method => (type, method)))
            .SelectMany(found => found.method.Body.Instructions
                .Where(instruction => instruction.Operand is GenericInstanceMethod { Name: "PublishEvent", DeclaringType.Name: "Messaging" })
                .Select(instruction => new PublishedEvent(
                    codebase.ServiceOf(found.type),
                    ((GenericInstanceMethod)instruction.Operand).GenericArguments[0],
                    instruction.Previous?.Operand as string)));
}
