using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Execution;
using Sofa.Execution.Data;
using Wolverine.EntityFrameworkCore;

namespace Sofa.Execution.Runs;

public sealed class RunChanges(IServiceScopeFactory scopes, TimeProvider time, RunQueueSignal queue, ILogger<RunChanges> logger)
{
    private const int TriesAgainstOtherChanges = 5;

    public Task<(Run? Run, bool Changed)> ChangeAsync(
        Guid runId, Func<Run, DateTimeOffset, bool> change, CancellationToken cancellation, object? alsoPublishedIfChanged = null) =>
        CommitAsync(async (outbox, now) =>
        {
            if (await outbox.DbContext.Runs.FindAsync([runId], cancellation) is not { } run)
            {
                return (null, false);
            }

            var hadEnded = run.HasEnded;
            var endWasKnown = run.EndIsKnown;
            if (!change(run, now))
            {
                return (run, false);
            }

            var endedNow = !hadEnded && run.HasEnded;
            var retry = endedNow ? run.RetryOnItsOwn(Guid.CreateVersion7(), now) : null;
            await outbox.PublishAsync(run.Changed);
            if (retry is not null)
            {
                outbox.DbContext.Runs.Add(retry);
                await outbox.PublishAsync(retry.Changed);
            }

            if (!endWasKnown && run.EndIsKnown)
            {
                await outbox.PublishAsync(run.Ended);
                logger.LogInformation("Run {RunId} (attempt {Attempt}) ended {State}: {Why}{Retry}",
                    run.Id, run.Attempt, run.State, run.Why ?? (run.Outcome is { } outcome ? $"with Outcome {outcome}" : $"asking Question {run.QuestionId}"),
                    retry is null ? "" : $"; retried as Run {retry.Id}");
            }

            if (alsoPublishedIfChanged is not null)
            {
                await outbox.PublishAsync(alsoPublishedIfChanged);
            }

            return (run, true);
        }, cancellation);

    public Task QueueAsync(Run run, CancellationToken cancellation) =>
        CommitAsync(async (outbox, _) =>
        {
            outbox.DbContext.Runs.Add(run);
            await outbox.PublishAsync(run.Changed);
            return (run, true);
        }, cancellation);

    public Task<(Run? Run, bool Changed)> RetryForAUserAsync(Guid runId, Guid byUserId, CancellationToken cancellation) =>
        CommitAsync(async (outbox, now) =>
        {
            if (await outbox.DbContext.Runs.FindAsync([runId], cancellation) is not { } run)
            {
                return (null, false);
            }

            if (run.RetryForAUser(Guid.CreateVersion7(), now) is not { } retry)
            {
                return (run, false);
            }

            outbox.DbContext.Runs.Add(retry);
            await outbox.PublishAsync(new RunRetriedByAUser(retry.Id, run.Id, run.WorkspaceId, run.WorkItemId, run.Phase, byUserId, now));
            await outbox.PublishAsync(run.Changed);
            await outbox.PublishAsync(retry.Changed);
            return (run, true);
        }, cancellation);

    private async Task<(Run? Run, bool Changed)> CommitAsync(
        Func<IDbContextOutbox<ExecutionDb>, DateTimeOffset, Task<(Run? Run, bool Changed)>> change, CancellationToken cancellation)
    {
        for (var attempt = 1; ; attempt++)
        {
            await using var scope = scopes.CreateAsyncScope();
            var outbox = scope.ServiceProvider.GetRequiredService<IDbContextOutbox<ExecutionDb>>();
            var changed = await change(outbox, time.GetUtcNow());
            if (!changed.Changed)
            {
                return changed;
            }

            try
            {
                await outbox.SaveChangesAndFlushMessagesAsync(cancellation);
            }
            catch (DbUpdateConcurrencyException) when (attempt < TriesAgainstOtherChanges)
            {
                continue;
            }

            queue.Wake();
            return changed;
        }
    }
}
