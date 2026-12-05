using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Intake;
using Sofa.Flow.Data;
using Wolverine;

namespace Sofa.Flow.WorkItems;

public static class FollowUpHandler
{
    public static async Task<OutgoingMessages> Handle(
        FollowUpAnswer filed, FlowDb db, WorkItemMoves moves, ILogger<FollowUpAnswer> logger, CancellationToken cancellation)
    {
        if (await moves.FindAsync(filed.WorkspaceId, filed.WorkItemId, cancellation) is not { } workItem)
        {
            return [];
        }

        var steps = workItem.Review.HearFollowUpFiled(filed.Finding, filed.Url);
        var outgoing = await moves.MessagesForAsync(workItem, steps, cancellation);
        logger.LogInformation("{Key}'s Finding {Finding} is a follow-up filed as {Url}", workItem.Key, filed.Finding, filed.Url);
        return outgoing;
    }

    public static async Task<OutgoingMessages> Handle(
        FollowedUpWorkMerged merged, FlowDb db, WorkItemMoves moves, ILogger<FollowedUpWorkMerged> logger, CancellationToken cancellation)
    {
        var rootId = merged.RootId;
        var followingUp = await db.WorkItems
            .Where(w => w.WorkspaceId == merged.WorkspaceId && !w.FollowedUpMerged && w.FollowsUp != null
                && (w.FollowsUp == rootId || db.WorkItems.Any(c => c.Id == w.FollowsUp && c.ParentId == rootId)))
            .Select(w => w.Id)
            .ToListAsync(cancellation);
        var outgoing = new OutgoingMessages();
        foreach (var id in followingUp)
        {
            var followUp = (await moves.FindAsync(merged.WorkspaceId, id, cancellation))!;
            var steps = followUp.FollowUp.HearFollowedUpMerged(await moves.FlowOfAsync(followUp.ProjectId, cancellation), moves.Now);
            outgoing.AddRange(await moves.MessagesForAsync(followUp, steps, cancellation));
            logger.LogInformation("{Key} heard that the work it follows up reached the main branch", followUp.Key);
        }

        return outgoing;
    }
}
