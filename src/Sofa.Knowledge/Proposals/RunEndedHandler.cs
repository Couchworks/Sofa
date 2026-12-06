using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;
using Sofa.Knowledge.Data;
using Sofa.Knowledge.Publishing;
using Wolverine;

namespace Sofa.Knowledge.Proposals;

public static class RunEndedHandler
{
    public static async Task<OutgoingMessages> Handle(
        RunEnded ended, KnowledgeDb db, ProposalLookups projects, Publishes publishes, TimeProvider time, ILogger<RunEnded> logger,
        CancellationToken cancellation)
    {
        var now = time.GetUtcNow();
        var proposals = KeptProposal.AllOf(ended, now);
        if (proposals.Count == 0 || await db.Proposals.AnyAsync(p => p.RunId == ended.RunId, cancellation))
        {
            return [];
        }

        db.Proposals.AddRange(proposals);
        logger.LogInformation("Run {RunId} of {WorkItemKey} proposed {Count} decisions and Terms: {Titles}",
            ended.RunId, ended.WorkItemKey, proposals.Count, string.Join("; ", proposals.Select(p => p.Details.Title)));

        var projectKey = await projects.KeyOfAsync(proposals[0].ProjectId, cancellation);
        if (ended.Phase != PhaseName.Plan)
        {
            var messages = new OutgoingMessages();
            messages.AddRange(proposals.Select(p => p.ToTheInbox(projectKey, now)).OfType<ProposalAwaitsUser>());
            return messages;
        }

        var gate = await projects.GateOfAsync(ended.WorkspaceId, ended.WorkItemId, cancellation);
        gate.HearAPlan();
        var ofAnEarlierPlan = await db.Proposals
            .Where(p => p.WorkspaceId == ended.WorkspaceId && p.WorkItemId == ended.WorkItemId && p.WaitsAtTheGate)
            .ToListAsync(cancellation);
        var leaving = gate.LeftBy(ended.RunId);
        var awaiting = new OutgoingMessages();
        awaiting.AddRange(ofAnEarlierPlan.Select(p => p.ToTheInbox(projectKey, now))
            .Concat(leaving is null ? [] : proposals.Select(p => p.LeaveTheGate(leaving, projectKey)))
            .OfType<ProposalAwaitsUser>());
        if (leaving is not null && publishes.Start(proposals, now) is { } writing)
        {
            awaiting.Add(writing);
        }

        return awaiting;
    }
}
