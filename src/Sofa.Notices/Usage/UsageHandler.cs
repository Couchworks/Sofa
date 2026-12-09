using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Notices;
using Sofa.Notices.Data;
using Sofa.Notices.Inbox;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace Sofa.Notices.Usage;

public static class UsageHandler
{
    private static readonly TimeSpan[] CooldownsWhileOtherRunsAddToTheSameDay =
    [
        .. Enumerable.Range(0, 12).Select(attempt => TimeSpan.FromMilliseconds(Math.Min(50 * (1 << attempt), 3_000))),
    ];

    public static void Configure(HandlerChain chain)
    {
        chain.OnException<DbUpdateConcurrencyException>().RetryWithCooldown(CooldownsWhileOtherRunsAddToTheSameDay);
        chain.OnException<DbUpdateException>(WriteRaces.LostToAnotherInsertOfTheSameRow).RetryWithCooldown(CooldownsWhileOtherRunsAddToTheSameDay);
    }

    public static async Task<OutgoingMessages> Handle(RunEnded ended, NoticesDb db, TimeProvider time, ILogger<RunEnded> logger, CancellationToken cancellation)
    {
        if (await UsageCounts.CountRunAsync(db, ended, time.GetUtcNow(), cancellation) is not { } warnings)
        {
            return [];
        }

        logger.LogInformation("Counted Run {RunId} of {Key} on Runner {RunnerId} in Usage, {Figures}",
            ended.RunId, ended.WorkItemKey ?? "a test Run", ended.RunnerId,
            ended.Figures is null ? "with no figures" : $"costing about ${ended.Figures.Cost.ToString(CultureInfo.InvariantCulture)}");
        foreach (var warning in warnings)
        {
            logger.LogInformation("Put a budget warning in the Inbox: {Title}", warning.Title);
        }

        var changed = new OutgoingMessages();
        changed.AddRange(warnings.Select(InboxRules.ChangeOf).Distinct());
        return changed;
    }

    public static async Task Handle(CountPreviewOpened opened, NoticesDb db, TimeProvider time, ILogger<CountPreviewOpened> logger, CancellationToken cancellation)
    {
        if (await UsageCounts.CountPreviewAsync(db, opened, time.GetUtcNow(), cancellation))
        {
            logger.LogInformation("Counted the Preview of Work Item {WorkItemId} opened in Project {ProjectId}", opened.WorkItemId, opened.ProjectId);
        }
    }
}
