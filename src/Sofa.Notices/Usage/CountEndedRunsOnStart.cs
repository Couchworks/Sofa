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
        var counted = (await scope.ServiceProvider.GetRequiredService<NoticesDb>().Counted.ToListAsync(stopping)).ToDictionary(c => c.Id, c => c.ByVendorAndModel);
        var caughtUp = 0;
        var byVendorAndModel = 0;
        foreach (var run in ended)
        {
            if (!counted.TryGetValue(run.RunId, out var countedByVendorAndModel))
            {
                caughtUp += await CountAsync(UsageCounts.CountRunAsync, run, stopping);
            }
            else if (!countedByVendorAndModel)
            {
                byVendorAndModel += await CountAsync(UsageCounts.CountByVendorAndModelAsync, run, stopping);
            }
        }

        logger.LogInformation("Counted {Count} Runs that ended before Notices heard them, of {Ended} ended Runs in Execution", caughtUp, ended.Count);
        logger.LogInformation("Counted {Count} Runs counted before Usage was kept by vendor and model by their vendor and model", byVendorAndModel);
    }

    private async Task<int> CountAsync<T>(Func<NoticesDb, RunEnded, DateTimeOffset, CancellationToken, Task<T>> count, RunEnded run, CancellationToken stopping)
    {
        for (var attempt = 1; ; attempt++)
        {
            await using var counting = scopes.CreateAsyncScope();
            var db = counting.ServiceProvider.GetRequiredService<NoticesDb>();
            try
            {
                if (await count(db, run, time.GetUtcNow(), stopping) is null or false)
                {
                    return 0;
                }

                await db.SaveChangesAsync(stopping);
                return 1;
            }
            catch (DbUpdateException) when (attempt < TriesAgainstAnotherCount)
            {
            }
        }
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
