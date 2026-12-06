using System.ComponentModel;

namespace Sofa.Contracts.Knowledge;

public sealed record ProposedTerm(
    [property: Description("The Term, as the glossary would name it, such as \"Saved filter\".")] string Name,
    [property: Description("What it means, in a sentence or two.")] string Definition,
    [property: Description("The words to avoid for it; none if there are none.")] IReadOnlyList<string>? Avoid,
    [property: Description("The glossary section it belongs in, as the glossary names it.")] string Section,
    [property: Description("The existing Term it replaces, by its name, if it redefines one; none otherwise.")] string? Redefines = null);
