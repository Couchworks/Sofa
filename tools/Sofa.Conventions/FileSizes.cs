using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sofa.Conventions;

public static class FileSizes
{
    public static IEnumerable<Finding> Of(IEnumerable<ParsedFile> files) =>
        files.GroupBy(PartialTypeOf)
            .SelectMany(group => group.Key is null
                ? group.Select(file => Of(file.Source.Path, file.Source.NonBlankLines, null))
                : [Of(group.First().Source.Path, group.Sum(file => file.Source.NonBlankLines), group.Key)])
            .OfType<Finding>();

    public static Finding? Of(string path, int lines, string? partialType) =>
        SizeRules.LevelOf(lines) is { } level
            ? new Finding(level, path, 1, $"has {lines} non-blank lines{(partialType is null ? "" : $" with the rest of partial {partialType}")}, {SizeRules.Over(level)}")
            : null;

    private static string? PartialTypeOf(ParsedFile file) =>
        file.TopLevelTypes.OfType<TypeDeclarationSyntax>()
            .FirstOrDefault(type => type.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PartialKeyword))) is { } partial
            ? $"{NamespaceOf(partial)}.{partial.Identifier.Text}"
            : null;

    private static string NamespaceOf(TypeDeclarationSyntax type) =>
        type.Parent is BaseNamespaceDeclarationSyntax inNamespace ? inNamespace.Name.ToString() : "";
}
