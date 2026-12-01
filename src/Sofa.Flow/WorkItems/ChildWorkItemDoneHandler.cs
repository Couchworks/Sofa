using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Flow;
using Sofa.Flow.Data;
using Wolverine;

namespace Sofa.Flow.WorkItems;

public static class ChildWorkItemDoneHandler
{
    public static async Task<OutgoingMessages> Handle(
        ChildWorkItemDone done, FlowDb db, WorkItemMoves moves, ILogger<ChildWorkItemDone> logger, CancellationToken cancellation)
    {
        var outgoing = new OutgoingMessages();
        if (await moves.FindAsync(done.WorkspaceId, done.RootId, cancellation) is not { } root)
        {
            return outgoing;
        }

        var children = await db.WorkItems.Include(w => w.Runs).Include(w => w.PhaseEnds).Include(w => w.Findings)
            .Where(w => w.ParentId == root.Id)
            .OrderBy(w => w.Number)
            .ToListAsync(cancellation);
        var doneIds = children.Where(c => c.State == WorkItemState.Done).Select(c => c.Id).ToHashSet();
        var flow = await moves.FlowOfAsync(root.ProjectId, cancellation);
        foreach (var child in children)
        {
            if (child.HearSiblingsDone(doneIds, flow, moves.Now) is { Count: > 0 } steps)
            {
                logger.LogInformation("{Key} is no longer blocked: every child blocking it is done", child.Key);
                outgoing.AddRange(await moves.MessagesForAsync(child, steps, cancellation));
            }
        }

        var finishing = root.HearChildrenDone(doneIds.Count, children.Count, flow, moves.Now);
        if (finishing.Count > 0)
        {
            logger.LogInformation("{Key} is done: every one of its {Children} children is done", root.Key, children.Count);
            outgoing.AddRange(await moves.MessagesForAsync(root, finishing, cancellation));
        }

        await db.SaveChangesAsync(cancellation);
        return outgoing;
    }
}
