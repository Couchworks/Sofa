using System.ComponentModel;

namespace Sofa.Contracts.Flow;

public sealed record ShowcaseCheck(
    [property: Description("The acceptance criterion this check shows, as the spec words it, or as you draw it from the plan when there is no spec.")] string Criterion,
    [property: Description("Where to look in the Preview: the address of the page the steps start from.")] string? Address,
    [property: Description("The steps a User takes in the Preview to see the criterion met, in order, each one action.")] IReadOnlyList<string> Steps,
    [property: Description("The path of this check's screenshot in your working directory, which you also attach; none only when the Run has no Preview.")] string? Screenshot = null);
