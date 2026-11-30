namespace Sofa.Flow.WorkItems;

public static class IntegrationPullRequests
{
    public static string BodyOf(WorkItem root, IReadOnlyList<WorkItem> children) =>
        $"""
        {root.Key} was split into child Work Items, each built and reviewed on its own and merged by Sofa into this Integration branch, {root.IntegrationBranch}:

        {string.Join('\n', children.Select(c => $"- **{c.Key}** {c.Title}"))}

        Their Reviews stand for this pull request. Merging it finishes {root.Key} and its Request, {root.RequestUrl}.
        """;
}
