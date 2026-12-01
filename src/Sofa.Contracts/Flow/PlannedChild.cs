using System.ComponentModel;

namespace Sofa.Contracts.Flow;

public sealed record PlannedChild(
    [property: Description("A short title for the child Work Item, as its pull request would name it.")] string Title,
    [property: Description("What this child covers and builds, in Markdown, so its Builder knows its part and what its siblings leave to it.")] string Covers,
    [property: Description("The spec's acceptance criteria this child meets, each as the spec words it; none if the spec has none for it.")]
    IReadOnlyList<string>? AcceptanceCriteria = null,
    [property: Description("The children that must be done before this one starts, by their place in this list, from 1; none if it can start at once.")]
    IReadOnlyList<int>? BlockedBy = null)
{
    public IReadOnlyList<string> Criteria => AcceptanceCriteria ?? [];

    public IReadOnlyList<int> Blockers => BlockedBy ?? [];
}
