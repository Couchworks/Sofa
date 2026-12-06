using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;
using Sofa.Knowledge.Data;
using Sofa.Knowledge.Publishing;
using Wolverine;

namespace Sofa.Knowledge.Proposals;

public static class PlanLeftItsGateHandler
{
    public static async Task<OutgoingMessages> Handle(
        PlanLeftItsGate left, KnowledgeDb db, ProposalLookups projects, Publishes publishes, ILogger<PlanLeftItsGate> logger, CancellationToken cancellation)
    {
        var gate = await projects.GateOfAsync(left.WorkspaceId, left.WorkItemId, cancellation);
        if (!gate.Hear(left))
        {
            return [];
        }

        var waiting = await db.Proposals
            .Where(p => p.WorkspaceId == left.WorkspaceId && p.WorkItemId == left.WorkItemId && p.WaitsAtTheGate)
            .OrderBy(p => p.ProposedAt).ThenBy(p => p.Place)
            .ToListAsync(cancellation);
        if (waiting.Count == 0)
        {
            return [];
        }

        var projectKey = await projects.KeyOfAsync(waiting[0].ProjectId, cancellation);
        var awaiting = waiting.Select(p => p.LeaveTheGate(left, projectKey)).ToList();
        var accepted = waiting.Where(p => p.State == ProposalState.Accepted).ToList();
        logger.LogInformation("{WorkItemKey}'s plan {Outcome}: User {UserId} accepted {Accepted} of its proposals with it ({Titles}), and {Waiting} wait in the Inbox",
            waiting[0].WorkItemKey, left.Outcome, left.ByUserId, accepted.Count, string.Join("; ", accepted.Select(p => p.Details.Title)),
            awaiting.Count(a => a is not null));
        var messages = new OutgoingMessages();
        messages.AddRange(awaiting.OfType<ProposalAwaitsUser>());
        if (publishes.Start(accepted, left.At) is { } writing)
        {
            messages.Add(writing);
        }

        return messages;
    }
}
