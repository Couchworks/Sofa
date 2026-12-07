using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Execution;
using Sofa.Notices.Data;

namespace Sofa.Notices.Usage;

public sealed class CountEndedRunsOnStart(IServiceScopeFactory scopes, TimeProvider time, ILogger<CountEndedRunsOnStart> logger) : BackgroundService
{
    private const int TriesAgainstAnotherCount = 5;

    private static readonly TimeSpan AsksExecutionAgainAfter = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        var ended = await EndedRunsAsync(stopping);
        await using var scope = scopes.CreateAsyncScope();
        var counted = (await scope.ServiceProvider.GetRequiredService<NoticesDb>().Counted.Select(c => c.Id).ToListAsync(stopping)).ToHashSet();
        var caughtUp = 0;
        foreach (var run in ended.Where(run => !counted.Contains(run.RunId)))
        {
            for (var attempt = 1; ; attempt++)
            {
                await using var counting = scopes.CreateAsyncScope();
                var db = counting.ServiceProvider.GetRequiredService<NoticesDb>();
                try
                {
                    if (await UsageCounts.CountRunAsync(db, run, time.GetUtcNow(), stopping) is not null)
                    {
                        await db.SaveChangesAsync(stopping);
                        caughtUp++;
                    }

                    break;
                }
                catch (DbUpdateException) when (attempt < TriesAgainstAnotherCount)
                {
                }
            }
        }

        logger.LogInformation("Counted {Count} Runs that ended before Notices heard them, of {Ended} ended Runs in Execution", caughtUp, ended.Count);
    }

    private async Task<List<RunEnded>> EndedRunsAsync(CancellationToken stopping)
    {
        while (true)
        {
            await using var scope = scopes.CreateAsyncScope();
            try
            {
                return await scope.ServiceProvider.GetRequiredService<ExecutionRuns>().EndedAsync(stopping);
            }
            catch (HttpRequestException unreachable)
            {
                logger.LogInformation("Notices will ask Execution for its ended Runs again: {Why}", unreachable.Message);
                await Task.Delay(AsksExecutionAgainAfter, time, stopping);
            }
        }
    }
}
