using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Execution;
using Sofa.Knowledge.Data;

namespace Sofa.Knowledge.Proposals;

public static class RunEndedHandler
{
    public static async Task Handle(RunEnded ended, KnowledgeDb db, TimeProvider time, ILogger<RunEnded> logger, CancellationToken cancellation)
    {
        var proposals = KeptProposal.AllOf(ended, time.GetUtcNow());
        if (proposals.Count == 0 || await db.Proposals.AnyAsync(p => p.RunId == ended.RunId, cancellation))
        {
            return;
        }

        db.Proposals.AddRange(proposals);
        logger.LogInformation("Run {RunId} of {WorkItemKey} proposed {Count} decisions and Terms: {Titles}",
            ended.RunId, ended.WorkItemKey, proposals.Count, string.Join("; ", proposals.Select(p => p.Details.Title)));
    }
}
