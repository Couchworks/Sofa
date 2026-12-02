using Microsoft.CodeAnalysis.CSharp;

namespace Sofa.Conventions;

public static class CodeConventions
{
    private const string CSharp = ".cs";

    private static readonly string[] TypeScript = [".ts", ".tsx"];

    public static IReadOnlyList<Finding> In(IReadOnlyList<string> roots)
    {
        var parsed = SourceFile.Under(roots, CSharp)
            .Select(source => new ParsedFile(source, CSharpSyntaxTree.ParseText(source.Text, path: source.Path).GetCompilationUnitRoot()))
            .ToList();
        return
        [
            .. parsed.SelectMany(Comments.In),
            .. parsed.SelectMany(TypesPerFile.In),
            .. FileSizes.Of(parsed),
            .. SourceFile.Under(roots, TypeScript).Select(source => FileSizes.Of(source.Path, source.NonBlankLines, null)).OfType<Finding>(),
        ];
    }
}
