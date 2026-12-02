using Microsoft.CodeAnalysis.CSharp;

namespace Sofa.Conventions;

public static class Comments
{
    private static readonly SyntaxKind[] Kinds =
    [
        SyntaxKind.SingleLineCommentTrivia,
        SyntaxKind.MultiLineCommentTrivia,
        SyntaxKind.SingleLineDocumentationCommentTrivia,
        SyntaxKind.MultiLineDocumentationCommentTrivia,
    ];

    public static IEnumerable<Finding> In(ParsedFile file) =>
        file.Root.DescendantTrivia(descendIntoTrivia: true)
            .Where(trivia => Kinds.Contains(trivia.Kind()))
            .Select(trivia => new Finding(
                Level.Error,
                file.Source.Path,
                trivia.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                "holds a comment: say the why in a name instead"));
}
