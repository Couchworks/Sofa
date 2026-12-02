using System.Text.RegularExpressions;

namespace Sofa.Conventions;

public static class BranchNames
{
    private static readonly Regex Conventional = new($"^(?:{ConventionalTypes.Alternatives})/[a-z0-9]+(?:-[a-z0-9]+)*$");

    public static IReadOnlyList<Finding> Of(string name) =>
        Conventional.IsMatch(name)
            ? []
            : [new Finding(Level.Error, null, 0, $"The branch {name} isn't named <type>/<short-kebab-description>, its type one of {ConventionalTypes.Named}")];
}
