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

public static class PlannedChildren
{
    public const int MostChildren = 10;
    public const int LongestTitle = 200;
    public const int LongestCovers = 10_000;
    public const int MostCriteria = 20;
    public const int LongestCriterion = 1_000;

    private const string TakeOutABlock = "No child can start before those blocking it are done, so take out a Block.";

    public static bool Split(IReadOnlyList<PlannedChild>? children) => children is { Count: >= 2 };

    public static string? ProblemWith(IReadOnlyList<PlannedChild> children)
    {
        if (children.Count > MostChildren)
        {
            return $"A plan lists at most {MostChildren} children; make each one larger.";
        }

        foreach (var (child, place) in children.Select((child, at) => (child, at + 1)))
        {
            if (ProblemWith(child, place, children.Count) is { } problem)
            {
                return problem;
            }
        }

        return CycleIn(children) is { } cycle ? Saying(cycle) : null;
    }

    private static string? ProblemWith(PlannedChild child, int place, int count) =>
        string.IsNullOrWhiteSpace(child.Title) || child.Title.Trim().Length > LongestTitle
            ? $"Child {place} needs a title of 1 to {LongestTitle} characters."
        : string.IsNullOrWhiteSpace(child.Covers) || child.Covers.Length > LongestCovers
            ? $"Child {place} needs what it covers, of 1 to {LongestCovers} characters of Markdown."
        : child.Criteria.Count > MostCriteria
            ? $"Child {place} meets at most {MostCriteria} acceptance criteria; name the ones it meets most directly."
        : child.Criteria.Any(c => string.IsNullOrWhiteSpace(c) || c.Length > LongestCriterion)
            ? $"Child {place}'s acceptance criteria are each 1 to {LongestCriterion} characters."
        : child.Blockers.Where(b => b < 1 || b > count).Select(b => (int?)b).FirstOrDefault() is { } outside
            ?$"Child {place} is blocked by {outside}, but the plan lists {count} children: name those blocking it by their place in the list, from 1 to {count}."
        : null;

    private static List<int>? CycleIn(IReadOnlyList<PlannedChild> children)
    {
        var done = new HashSet<int>();
        var path = new List<int>();

        List<int>? From(int place)
        {
            if (path.IndexOf(place) is var at and >= 0)
            {
                return path[at..];
            }

            if (!done.Add(place))
            {
                return null;
            }

            path.Add(place);
            foreach (var blocker in children[place - 1].Blockers)
            {
                if (From(blocker) is { } cycle)
                {
                    return cycle;
                }
            }

            path.RemoveAt(path.Count - 1);
            return null;
        }

        return Enumerable.Range(1, children.Count).Select(From).FirstOrDefault(cycle => cycle is not null);
    }

    private static string Saying(List<int> cycle)
    {
        if (cycle.Count == 1)
        {
            return $"Child {cycle[0]} is blocked by itself. {TakeOutABlock}";
        }

        var links = cycle.Select((place, at) => (place, blocker: cycle[(at + 1) % cycle.Count])).ToList();
        var said = links.Select((link, at) => at == 0 ? $"{link.place} is blocked by {link.blocker}" : $"{link.place} by {link.blocker}").ToList();
        return $"Children {Together(cycle.Select(p => p.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList())} block each other in a cycle: {Together(said)}. {TakeOutABlock}";
    }

    private static string Together(List<string> said) =>
        said.Count == 1 ? said[0] : $"{string.Join(", ", said[..^1])} and {said[^1]}";
}
