using Microsoft.EntityFrameworkCore;
using Sofa.Flow.Data;

namespace Sofa.Flow.Projects;

public static class OlderProjects
{
    public static async Task FillInWhatTheyLackAsync(FlowDb db, TimeProvider time, ILogger logger, CancellationToken cancellation)
    {
        foreach (var project in await db.Projects.OrderBy(p => p.Key).ToListAsync(cancellation))
        {
            var agents = await db.Agents.Where(a => a.ProjectId == project.Id).ToListAsync(cancellation);
            var phases = await db.Phases.Where(p => p.ProjectId == project.Id).ToListAsync(cancellation);
            var (added, addedPhases) = DefaultFlow.FillInWhatAnOlderProjectLacks(agents, phases, time.GetUtcNow());
            if (added.Count == 0 && addedPhases.Count == 0)
            {
                continue;
            }

            db.Agents.AddRange(added);
            db.Phases.AddRange(addedPhases);
            await db.SaveChangesAsync(cancellation);
            logger.LogInformation("Gave Project {Key} the default Flow's {Agents} and {Phases}",
                project.Key, string.Join(", ", added.Select(a => a.Name)), string.Join(", ", addedPhases.Select(p => p.Name)));
        }
    }
}
