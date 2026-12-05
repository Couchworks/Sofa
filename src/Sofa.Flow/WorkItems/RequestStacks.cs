namespace Sofa.Flow.WorkItems;

public static class RequestStacks
{
    public static IReadOnlyList<WorkItem> Below(WorkItem root, IReadOnlyCollection<WorkItem> rootsOfTheProject)
    {
        var byRequest = rootsOfTheProject.ToDictionary(r => r.RequestId);
        var reached = new HashSet<Guid>();
        var toVisit = new Queue<Guid>(root.BlockedByRequests);
        while (toVisit.TryDequeue(out var visiting))
        {
            if (visiting == root.RequestId || !reached.Add(visiting))
            {
                continue;
            }

            foreach (var next in byRequest.GetValueOrDefault(visiting)?.BlockedByRequests ?? [])
            {
                toVisit.Enqueue(next);
            }
        }

        return [.. rootsOfTheProject.Where(r => reached.Contains(r.RequestId)).OrderBy(r => r.Number)];
    }

    public static IReadOnlyList<WorkItem> Above(WorkItem root, IReadOnlyCollection<WorkItem> rootsOfTheProject) =>
        [.. rootsOfTheProject.Where(r => r.RequestId != root.RequestId && Below(r, rootsOfTheProject).Any(b => b.RequestId == root.RequestId)).OrderBy(r => r.Number)];
}
