using System.Globalization;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Notices;
using Sofa.Notices.Data;

namespace Sofa.Notices.Usage;

public static class UsageHandler
{
    public static async Task Handle(RunEnded ended, NoticesDb db, TimeProvider time, ILogger<RunEnded> logger, CancellationToken cancellation)
    {
        if (await UsageCounts.CountRunAsync(db, ended, time.GetUtcNow(), cancellation))
        {
            logger.LogInformation("Counted Run {RunId} of {Key} on Runner {RunnerId} in Usage, {Figures}",
                ended.RunId, ended.WorkItemKey ?? "a test Run", ended.RunnerId,
                ended.Figures is null ? "with no figures" : $"costing about ${ended.Figures.Cost.ToString(CultureInfo.InvariantCulture)}");
        }
    }

    public static async Task Handle(CountPreviewOpened opened, NoticesDb db, TimeProvider time, ILogger<CountPreviewOpened> logger, CancellationToken cancellation)
    {
        if (await UsageCounts.CountPreviewAsync(db, opened, time.GetUtcNow(), cancellation))
        {
            logger.LogInformation("Counted the Preview of Work Item {WorkItemId} opened in Project {ProjectId}", opened.WorkItemId, opened.ProjectId);
        }
    }
}
