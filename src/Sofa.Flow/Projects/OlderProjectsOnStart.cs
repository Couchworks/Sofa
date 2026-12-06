using Microsoft.EntityFrameworkCore;
using Sofa.Flow.Data;
using Wolverine.EntityFrameworkCore;

namespace Sofa.Flow.Projects;

public sealed class OlderProjectsOnStart(IServiceScopeFactory scopes, TimeProvider time, ILogger<OlderProjectsOnStart> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        await using var scope = scopes.CreateAsyncScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IDbContextOutbox<FlowDb>>();
        var db = outbox.DbContext;
        foreach (var project in await db.Projects.OrderBy(p => p.Key).ToListAsync(stopping))
        {
            var agents = await db.Agents.Where(a => a.ProjectId == project.Id).ToListAsync(stopping);
            var phases = await db.Phases.Where(p => p.ProjectId == project.Id).ToListAsync(stopping);
            var (added, addedPhases) = DefaultFlow.FillInWhatAnOlderProjectLacks(agents, phases, time.GetUtcNow());
            var broughtUpToDate = EarlierDefaultInstructions.BringUpToDate(phases);
            if (added.Count == 0 && addedPhases.Count == 0 && broughtUpToDate.Count == 0)
            {
                continue;
            }

            db.Agents.AddRange(added);
            db.Phases.AddRange(addedPhases);
            foreach (var registration in ProjectHandler.RegistrationsOf(added))
            {
                await outbox.SendAsync(registration);
            }

            await outbox.SaveChangesAndFlushMessagesAsync(stopping);
            if (broughtUpToDate.Count > 0)
            {
                logger.LogInformation("Gave Project {Key}'s {Phases} the default instructions of today, as they had an earlier default's",
                    project.Key, string.Join(", ", broughtUpToDate.Select(p => p.Name)));
            }

            if (added.Count == 0 && addedPhases.Count == 0)
            {
                continue;
            }

            logger.LogInformation("Gave Project {Key} the default Flow's {Agents} and {Phases}, asking Identity to register each Agent",
                project.Key, string.Join(", ", added.Select(a => a.Name)), string.Join(", ", addedPhases.Select(p => p.Name)));
        }
    }
}
