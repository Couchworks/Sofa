using System.Text.RegularExpressions;

namespace Sofa.ArchitectureTests;

public static partial class OptionsClasses
{
    private const string OptionsSuffix = "Options";
    private const string Section = "Section";

    public static IReadOnlyList<string> In(Codebase codebase) =>
    [
        .. codebase.ServiceSources.SelectMany(NotInAFileOfTheirOwn),
        .. codebase.ServiceTypes
            .Where(type => type.Name.EndsWith(OptionsSuffix, StringComparison.Ordinal)
                && !type.Fields.Any(field => field.Name == Section && field.HasConstant))
            .Select(type => $"{type.FullName} has no {Section} to be bound from"),
    ];

    private static IEnumerable<string> NotInAFileOfTheirOwn(SourceFile source)
    {
        var declared = TopLevelType().Matches(source.Text).Select(match => match.Groups[1].Value).ToList();
        return declared
            .Where(name => name.EndsWith(OptionsSuffix, StringComparison.Ordinal) && (declared.Count > 1 || source.Name != name + ".cs"))
            .Select(name => $"{source.Service}/{source.Path} holds {name}, which wants a file of its own");
    }

    [GeneratedRegex(@"^(?:public |internal )?(?:(?:sealed|static|abstract|partial|readonly) )*(?:class|record|struct|interface|enum) (\w+)", RegexOptions.Multiline)]
    private static partial Regex TopLevelType();
}
