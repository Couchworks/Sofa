namespace Sofa.Flow.Runs;

public sealed record PartOfASplit(
    string RootKey,
    string RootTitle,
    int Place,
    string Covers,
    IReadOnlyList<string> Criteria,
    IReadOnlyList<SiblingInBrief> Siblings,
    string? IntegrationBranch = null);
