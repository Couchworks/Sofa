using System.Text.RegularExpressions;
using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public static class ContractsUsedByOneService
{
    public static IReadOnlyList<string> In(Codebase codebase)
    {
        var contracts = codebase.Contracts.ToList();
        var users = contracts.ToDictionary(contract => contract.FullName, contract => UsersOf(contract, codebase));
        foreach (var type in codebase.OutsideContracts)
        {
            foreach (var used in TypeUses.Of(type).Select(used => used.FullName).Where(users.ContainsKey))
            {
                users[used].Add(codebase.ServiceOf(type));
            }
        }

        SpreadToParts(users, contracts);
        return
        [
            .. users.Where(used => used.Value.Count < 2)
                .Select(used => used.Value.Count == 0 ? $"{used.Key} is used by no service" : $"{used.Key} is used by {used.Value.Single()} alone")
                .Order(StringComparer.Ordinal),
        ];
    }

    private static HashSet<string> UsersOf(TypeDefinition contract, Codebase codebase)
    {
        if (!(contract.IsAbstract && contract.IsSealed))
        {
            return [];
        }

        var mentioned = new Regex($@"(?<![\w.]){contract.Name}\.");
        return
        [
            .. codebase.Sources
                .Where(source => source.Service != "Contracts" && mentioned.IsMatch(source.Text))
                .Select(source => source.Service),
        ];
    }

    private static void SpreadToParts(Dictionary<string, HashSet<string>> users, IEnumerable<TypeDefinition> contracts)
    {
        var parts = contracts.ToDictionary(contract => contract.FullName, contract =>
            Codebase.WithNested(contract).SelectMany(TypeUses.Of).Select(used => used.FullName)
                .Where(used => used != contract.FullName && users.ContainsKey(used)).ToHashSet());
        for (var spreading = true; spreading;)
        {
            spreading = false;
            foreach (var (whole, itsParts) in parts)
            {
                foreach (var part in itsParts)
                {
                    var before = users[part].Count;
                    users[part].UnionWith(users[whole]);
                    spreading |= users[part].Count > before;
                }
            }
        }
    }
}
