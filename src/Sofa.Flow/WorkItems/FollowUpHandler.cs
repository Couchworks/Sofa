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

        var steps = workItem.HearFollowUpFiled(filed.Finding, filed.Url);
        var outgoing = await moves.MessagesForAsync(workItem, steps, cancellation);
        await db.SaveChangesAsync(cancellation);
        logger.LogInformation("{Key}'s Finding {Finding} is a follow-up filed as {Url}", workItem.Key, filed.Finding, filed.Url);
        return outgoing;
    }
}
