using System.Xml.Linq;
using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public sealed class Codebase(
    IReadOnlyDictionary<ModuleDefinition, string> projects,
    IReadOnlyList<SourceFile> sources,
    IReadOnlyList<ModuleDefinition> testModules,
    IReadOnlyList<SourceFile> testSources)
{
    private const string ContractsNamespace = "Sofa.Contracts";
    private const string SofasNamespace = "Sofa.";
    private const string ServicesType = "Sofa.Contracts.SofaServices";
    private const string UnitTests = "UnitTests";
    private const string IntegrationTests = "IntegrationTests";

    private static readonly string[] TestProjects = [UnitTests, IntegrationTests];

    private static readonly Lazy<Codebase> Sofas = new(() => new(
        Directory.GetFiles(Repository.Services, "*.csproj", SearchOption.AllDirectories)
            .ToDictionary(ModuleOf, project => Path.GetFileNameWithoutExtension(project)[("Sofa.".Length)..]),
        SourceFile.Under(Repository.Services),
        [.. TestProjects.Select(ReadBuiltTests)],
        TestSourcesUnder(Repository.Tests)));

    private static readonly Lazy<Codebase> Planteds = new(() =>
    {
        var planted = Read("Sofa.ArchitectureTests.Planted");
        return new(
            new Dictionary<ModuleDefinition, string> { [planted] = "ArchitectureTests" },
            SourceFile.Under(Repository.Planted),
            [planted],
            TestSourcesUnder(Repository.Planted));
    });

    public static Codebase Sofa => Sofas.Value;

    public static Codebase Planted => Planteds.Value;

    public IReadOnlyList<SourceFile> Sources => sources;

    public IEnumerable<TypeDefinition> Types =>
        projects.Keys.SelectMany(module => module.Types).Where(type => type.Name != "<Module>" && !IsTest(type)).SelectMany(WithNested);

    public IEnumerable<TypeDefinition> UnitTestTypes => TestTypesOf(UnitTests);

    public IEnumerable<TypeDefinition> IntegrationTestTypes => TestTypesOf(IntegrationTests);

    public IEnumerable<SourceFile> UnitTestSources => testSources.Where(source => source.Service == UnitTests);

    public IReadOnlyDictionary<string, string> SofaServices => ConstantsOf(ServicesType);

    public IReadOnlySet<string> Services => SofaServices.Keys.ToHashSet();

    public IEnumerable<SourceFile> ServiceSources => sources.Where(source => Services.Contains(source.Service));

    public IEnumerable<TypeDefinition> ServiceTypes
    {
        get
        {
            var services = Services;
            return projects.Keys.SelectMany(module => module.Types)
                .Where(type => type.Namespace.StartsWith(SofasNamespace, StringComparison.Ordinal)
                    && !type.Name.StartsWith('<')
                    && services.Contains(ServiceOf(type)));
        }
    }

    public IEnumerable<TypeDefinition> Contracts =>
        projects.Keys.SelectMany(module => module.Types).Where(type => type.IsPublic && IsContract(type));

    public IEnumerable<TypeDefinition> OutsideContracts => Types.Where(type => !IsContract(Outermost(type)));

    public static bool IsContract(TypeReference type) =>
        type.Namespace == ContractsNamespace || type.Namespace.StartsWith(ContractsNamespace + ".", StringComparison.Ordinal);

    public static string? ContractsFolderOf(TypeReference type) =>
        type.Namespace.StartsWith(ContractsNamespace + ".", StringComparison.Ordinal)
            ? type.Namespace[(ContractsNamespace.Length + 1)..].Split('.')[0]
            : null;

    public string ServiceOf(TypeDefinition type)
    {
        var outermost = Outermost(type);
        return outermost.Namespace.StartsWith(SofasNamespace, StringComparison.Ordinal)
            ? outermost.Namespace.Split('.')[1]
            : projects[outermost.Module];
    }

    public IReadOnlyDictionary<string, string> ConstantsOf(string typeFullName) =>
        Types.Where(type => type.FullName == typeFullName)
            .SelectMany(type => type.Fields)
            .Where(field => field.HasConstant && field.Constant is string)
            .ToDictionary(field => field.Name, field => (string)field.Constant);

    public string NameOf(TypeDefinition type) =>
        Outermost(type) is { Namespace.Length: 0 } outermost ? $"{ServiceOf(outermost)}'s {outermost.Name}" : Outermost(type).FullName;

    public static string OutermostNamespaceOf(TypeReference type) =>
        type.DeclaringType is { } declaring ? OutermostNamespaceOf(declaring) : type.Namespace;

    public static TypeDefinition Outermost(TypeDefinition type) =>
        type.DeclaringType is { } declaring ? Outermost(declaring) : type;

    public static IEnumerable<TypeDefinition> WithNested(TypeDefinition type) =>
        type.NestedTypes.SelectMany(WithNested).Prepend(type);

    private IEnumerable<TypeDefinition> TestTypesOf(string project) =>
        testModules.SelectMany(module => module.Types)
            .Where(type => IsTestOf(type, project))
            .SelectMany(WithNested);

    private static bool IsTest(TypeDefinition type) => TestProjects.Any(project => IsTestOf(type, project));

    private static bool IsTestOf(TypeDefinition type, string project) =>
        type.Namespace == SofasNamespace + project || type.Namespace.StartsWith(SofasNamespace + project + ".", StringComparison.Ordinal);

    private static IReadOnlyList<SourceFile> TestSourcesUnder(string directory) =>
        [.. SourceFile.Under(directory).Where(source => TestProjects.Contains(source.Service))];

    private static ModuleDefinition ReadBuiltTests(string project) =>
        ModuleDefinition.ReadModule(Path.Combine(
            Repository.Tests,
            SofasNamespace + project,
            Path.GetRelativePath(Repository.ArchitectureTests, AppContext.BaseDirectory),
            SofasNamespace + project + ".dll"));

    private static ModuleDefinition ModuleOf(string project) =>
        Read(XDocument.Load(project).Descendants("AssemblyName").SingleOrDefault()?.Value
            ?? Path.GetFileNameWithoutExtension(project));

    private static ModuleDefinition Read(string assembly) =>
        ModuleDefinition.ReadModule(Path.Combine(AppContext.BaseDirectory, assembly + ".dll"));
}
