using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sofa.Conventions;

public sealed record ParsedFile(SourceFile Source, CompilationUnitSyntax Root)
{
    public IReadOnlyList<MemberDeclarationSyntax> TopLevelTypes =>
    [
        .. Root.Members.SelectMany(member => member is BaseNamespaceDeclarationSyntax inNamespace ? inNamespace.Members : [member])
            .Where(member => member is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax),
    ];

    public int LineOf(SyntaxNode node) => node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
}
