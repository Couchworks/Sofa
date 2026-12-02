using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sofa.Conventions;

public static class TypesPerFile
{
    private const string PlantedArchitectureViolations = "Sofa.ArchitectureTests.Planted";

    public static IEnumerable<Finding> In(ParsedFile file)
    {
        if (file.Source.Path.Split('/').Contains(PlantedArchitectureViolations))
        {
            yield break;
        }

        var types = file.TopLevelTypes;
        var named = Path.GetFileNameWithoutExtension(file.Source.Path);
        if (types.Count > 1)
        {
            yield return new Finding(Level.Error, file.Source.Path, file.LineOf(types[1]),
                $"holds {types.Count} types ({string.Join(", ", types.Select(NameOf))}): give each a file of its own");
        }
        else if (types is [var only] && NameOf(only) != named)
        {
            yield return new Finding(Level.Error, file.Source.Path, file.LineOf(only), $"holds {NameOf(only)}, so it's named {NameOf(only)}.cs");
        }
    }

    public static string NameOf(MemberDeclarationSyntax type) => type switch
    {
        BaseTypeDeclarationSyntax declared => declared.Identifier.Text,
        DelegateDeclarationSyntax declared => declared.Identifier.Text,
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };
}
