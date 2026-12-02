using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public static class TypedClients
{
    private const string HttpClient = "System.Net.Http.HttpClient";
    private const string Constructor = ".ctor";

    private static readonly string[] OutsideSystems = ["GitHub"];

    public static IReadOnlyList<string> In(Codebase codebase)
    {
        var clients = codebase.ServiceTypes.Where(IsATypedClient).ToList();
        return
        [
            .. clients
                .Where(client => !IsNamedForAnotherService(client, codebase))
                .Select(client => $"{client.FullName} is a typed client named for no other service"),
            .. clients
                .GroupBy(client => (Service: codebase.ServiceOf(client), client.Name))
                .Where(named => named.Count() > 1)
                .Select(named => $"{named.Key.Service} has {named.Count()} typed clients named {named.Key.Name}"),
        ];
    }

    private static bool IsATypedClient(TypeDefinition type) =>
        type.Methods.Any(method => method.Name == Constructor && method.IsPublic
            && method.Parameters.Any(parameter => parameter.ParameterType.FullName == HttpClient));

    private static bool IsNamedForAnotherService(TypeDefinition client, Codebase codebase) =>
        codebase.Services.Where(service => service != codebase.ServiceOf(client)).Concat(OutsideSystems)
            .Any(target => client.Name.StartsWith(target, StringComparison.Ordinal) && client.Name.Length > target.Length);
}
