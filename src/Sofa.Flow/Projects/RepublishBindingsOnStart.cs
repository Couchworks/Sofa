using Microsoft.EntityFrameworkCore;
using Sofa.Flow.Data;
using Wolverine;

namespace Sofa.Flow.Projects;

public sealed class RepublishBindingsOnStart(IServiceScopeFactory scopes, ILogger<RepublishBindingsOnStart> logger) : FlowWorkOnStart(scopes)
{
    protected override async Task WorkAsync(FlowDb db, IMessageBus bus, CancellationToken stopping)
    {
        var projects = await db.Projects.AsNoTracking().ToListAsync(stopping);
        foreach (var project in projects)
        {
            await bus.PublishAsync(project.Bound);
        }

        logger.LogInformation("Published the bindings of {Count} Projects on starting", projects.Count);
    }
}
