using Sofa.Contracts.Flow;
using Wolverine;

namespace Sofa.Flow.WorkItems;

public static class TrackHandler
{
    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(
        ChangeTrack command, WorkItemMoves moves, ILogger<ChangeTrack> logger, CancellationToken cancellation)
    {
        var taken = await moves.DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey,
            (workItem, _) => workItem.ChangeTrack(command.Track), cancellation);
        if (taken.Item1.Refusal is null)
        {
            logger.LogInformation("User {UserId} put {Key} on the {Track} Track", command.ByUserId, command.WorkItemKey, command.Track);
        }

        return taken;
    }
}
