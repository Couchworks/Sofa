using Microsoft.EntityFrameworkCore;

namespace Sofa.Flow.Projects;

public static class ProjectQueries
{
    public static Task<Project?> OfKeyAsync(this IQueryable<Project> projects, Guid workspaceId, string key, CancellationToken cancellation)
    {
        var normalized = ProjectRules.NormalizeKey(key);
        return projects.SingleOrDefaultAsync(p => p.WorkspaceId == workspaceId && p.Key == normalized, cancellation);
    }
}
