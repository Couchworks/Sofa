using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Code;
using Sofa.Flow.Data;
using Wolverine;

namespace Sofa.Flow.WorkItems;

public static class IntegrationBranchHandler
{
    public static async Task<OutgoingMessages> Handle(
        IntegrationBranchAnswer made, FlowDb db, WorkItemMoves moves, ILogger<IntegrationBranchAnswer> logger, CancellationToken cancellation)
    {
        var outgoing = new OutgoingMessages();
        var root = await db.WorkItems.AsNoTracking()
            .SingleOrDefaultAsync(w => w.WorkspaceId == made.WorkspaceId && w.ProjectId == made.ProjectId && w.Key == made.RootKey, cancellation);
        if (root is null || root.IntegrationBranch != made.Branch)
        {
            logger.LogWarning("Flow has no root {Key} whose Integration branch is {Branch}", made.RootKey, made.Branch);
            return outgoing;
        }

        var children = await db.WorkItems.Include(w => w.Runs).Include(w => w.PhaseEnds).Include(w => w.Findings)
            .Where(w => w.ParentId == root.Id)
            .OrderBy(w => w.Number)
            .ToListAsync(cancellation);
        var flow = await moves.FlowOfAsync(root.ProjectId, cancellation);
        foreach (var child in children)
        {
            outgoing.AddRange(await moves.MessagesForAsync(child, child.Begin(flow, moves.Now), cancellation));
        }

        await db.SaveChangesAsync(cancellation);
        logger.LogInformation("{Key}'s Integration branch {Branch} is made, so its children begin", made.RootKey, made.Branch);
        return outgoing;
    }
}
