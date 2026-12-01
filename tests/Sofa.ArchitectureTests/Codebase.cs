using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public sealed class Codebase(IReadOnlyList<ModuleDefinition> modules)
{
    private const string ContractsNamespace = "Sofa.Contracts";

    private static readonly Lazy<Codebase> Sofas = new(() => new(
    [
        .. Directory.GetFiles(AppContext.BaseDirectory, "Sofa.*.dll")
            .Where(file => !Path.GetFileName(file).StartsWith("Sofa.ArchitectureTests", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(Read),
    ]));

    private static readonly Lazy<Codebase> Planteds = new(() =>
        new([Read(Path.Combine(AppContext.BaseDirectory, "Sofa.ArchitectureTests.Planted.dll"))]));

    public static Codebase Sofa => Sofas.Value;

    public static Codebase Planted => Planteds.Value;

    public IEnumerable<TypeDefinition> Types =>
        modules.SelectMany(module => module.Types).Where(type => type.Name != "<Module>").SelectMany(WithNested);

    public IEnumerable<TypeDefinition> Contracts =>
        modules.SelectMany(module => module.Types).Where(type => type.IsPublic && IsContract(type));

    public IEnumerable<TypeDefinition> OutsideContracts => Types.Where(type => !IsContract(Outermost(type)));

    public static bool IsContract(TypeReference type) =>
        type.Namespace == ContractsNamespace || type.Namespace.StartsWith(ContractsNamespace + ".", StringComparison.Ordinal);

    public static string? ContractsFolderOf(TypeReference type) =>
        type.Namespace.StartsWith(ContractsNamespace + ".", StringComparison.Ordinal)
            ? type.Namespace[(ContractsNamespace.Length + 1)..].Split('.')[0]
            : null;

    public static string ServiceOf(TypeDefinition type)
    {
        var outermost = Outermost(type);
        return outermost.Namespace.StartsWith("Sofa.", StringComparison.Ordinal)
            ? outermost.Namespace.Split('.')[1]
            : outermost.Module.Assembly.Name.Name.Split('.')[1];
    }

    public IReadOnlyDictionary<string, string> ConstantsOf(string typeFullName) =>
        Types.Where(type => type.FullName == typeFullName)
            .SelectMany(type => type.Fields)
            .Where(field => field.HasConstant && field.Constant is string)
            .ToDictionary(field => field.Name, field => (string)field.Constant);

    public static TypeDefinition Outermost(TypeDefinition type) =>
        type.DeclaringType is { } declaring ? Outermost(declaring) : type;

    private static IEnumerable<TypeDefinition> WithNested(TypeDefinition type) =>
        type.NestedTypes.SelectMany(WithNested).Prepend(type);

    private static ModuleDefinition Read(string file) => ModuleDefinition.ReadModule(file);
}
