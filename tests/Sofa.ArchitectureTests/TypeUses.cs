using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Sofa.ArchitectureTests;

public static class TypeUses
{
    public static IEnumerable<TypeReference> Of(TypeDefinition type) =>
        Signature(type).Concat(type.Methods.Where(method => method.HasBody).SelectMany(Body)).SelectMany(Unwrapped);

    private static IEnumerable<TypeReference> Signature(TypeDefinition type) =>
    [
        .. type.BaseType is { } baseType ? [baseType] : Array.Empty<TypeReference>(),
        .. type.Interfaces.Select(implemented => implemented.InterfaceType),
        .. Attributes(type.CustomAttributes),
        .. type.Fields.Select(field => field.FieldType),
        .. type.Fields.SelectMany(field => Attributes(field.CustomAttributes)),
        .. type.Properties.Select(property => property.PropertyType),
        .. type.Properties.SelectMany(property => Attributes(property.CustomAttributes)),
        .. type.Methods.SelectMany(Signature),
    ];

    private static IEnumerable<TypeReference> Signature(MethodReference method) =>
    [
        method.DeclaringType,
        method.ReturnType,
        .. method.Parameters.Select(parameter => parameter.ParameterType),
        .. method is GenericInstanceMethod generic ? generic.GenericArguments : [],
    ];

    private static IEnumerable<TypeReference> Body(MethodDefinition method) =>
    [
        .. method.Body.Variables.Select(variable => variable.VariableType),
        .. method.Body.Instructions.SelectMany(Operand),
    ];

    private static IEnumerable<TypeReference> Operand(Instruction instruction) => instruction.Operand switch
    {
        TypeReference type => [type],
        MethodReference method => Signature(method),
        FieldReference field => [field.DeclaringType, field.FieldType],
        _ => [],
    };

    private static IEnumerable<TypeReference> Attributes(IEnumerable<CustomAttribute> attributes) =>
        attributes.SelectMany(attribute => attribute.ConstructorArguments
            .Select(argument => argument.Value)
            .OfType<TypeReference>()
            .Prepend(attribute.AttributeType));

    private static IEnumerable<TypeReference> Unwrapped(TypeReference type) => type switch
    {
        GenericParameter => [],
        GenericInstanceType generic => generic.GenericArguments.SelectMany(Unwrapped).Concat(Unwrapped(generic.ElementType)),
        TypeSpecification specification => Unwrapped(specification.ElementType),
        _ => type.DeclaringType is { } declaring ? Unwrapped(declaring).Prepend(type) : [type],
    };
}
