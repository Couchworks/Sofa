using Wolverine;

namespace Sofa.Flow.WorkItems;

public static class StackHandler
{
    public static async Task<OutgoingMessages> Handle(StackToCheck check, WorkItemMoves moves, ILogger<StackToCheck> logger, CancellationToken cancellation)
    {
        if (await moves.RootInProjectAsync(check.ProjectId, check.UpperKey, cancellation) is not { } upper)
        {
            return [];
        }

        var flow = await moves.FlowOfAsync(check.ProjectId, cancellation);
        var outgoing = new OutgoingMessages();
        foreach (var acceptedWithIt in await moves.AcceptedWithAsync(check.ProjectId, check.UpperKey, cancellation))
        {
            var steps = acceptedWithIt.Validate.HearItsStack(upper, flow, moves.Now);
            if (steps.Count == 0)
            {
                continue;
            }

            logger.LogInformation("{Key}, accepted with {Upper}, heard {Upper} is {State}: it is {Now}", acceptedWithIt.Key, upper.Key, upper.Key, upper.State,
                acceptedWithIt.State);
            outgoing.AddRange(await moves.MessagesForAsync(acceptedWithIt, steps, cancellation));
        }

        return outgoing;
    }
}
