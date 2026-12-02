using Mono.Cecil;

namespace Sofa.ArchitectureTests;

public static class FakesOfTheirOwn
{
    private const string SharedFakes = "Sofa.UnitTests.Fakes";

    private static readonly string[] Shared = ["HttpMessageHandler", "TimeProvider"];

    public static IReadOnlyList<string> In(Codebase codebase) =>
    [
        .. codebase.UnitTestTypes
            .Where(type => Codebase.OutermostNamespaceOf(type) != SharedFakes)
            .SelectMany(type => Shared.Where(shared => Inheritance.From(type, shared))
                .Select(shared => $"{Codebase.Outermost(type).FullName} defines its own {shared}"))
            .Distinct()
            .Order(StringComparer.Ordinal),
    ];
}
