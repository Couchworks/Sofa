using Sofa.Contracts.Knowledge;
using Sofa.Knowledge.Data;
using Wolverine;

namespace Sofa.Knowledge.Proposals;

public static class ProposalHandler
{
    public static Task<(ProposalAnswer, OutgoingMessages)> Handle(
        AcceptProposal command, KnowledgeDb db, TimeProvider time, ILogger<AcceptProposal> logger, CancellationToken cancellation) =>
        DecideAsync(command.WorkspaceId, command.ProposalId, db, cancellation, proposal =>
        {
            var problem = proposal.Accept(command.ByUserId, time.GetUtcNow(), command.EditedDecision, command.EditedTerm);
            if (problem is null)
            {
                logger.LogInformation("User {UserId} accepted {Heading} of {WorkItemKey}{Edited}",
                    command.ByUserId, proposal.Heading, proposal.WorkItemKey, proposal.Edited ? ", edited" : "");
            }

            return problem;
        });

    public static Task<(ProposalAnswer, OutgoingMessages)> Handle(
        RejectProposal command, KnowledgeDb db, TimeProvider time, ILogger<RejectProposal> logger, CancellationToken cancellation) =>
        DecideAsync(command.WorkspaceId, command.ProposalId, db, cancellation, proposal =>
        {
            var problem = proposal.Reject(command.ByUserId, command.Reason, time.GetUtcNow());
            if (problem is null)
            {
                logger.LogInformation("User {UserId} rejected {Heading} of {WorkItemKey}: {Reason}",
                    command.ByUserId, proposal.Heading, proposal.WorkItemKey, proposal.Reason);
            }

            return problem;
        });

    private static async Task<(ProposalAnswer, OutgoingMessages)> DecideAsync(
        Guid workspaceId, Guid proposalId, KnowledgeDb db, CancellationToken cancellation, Func<KeptProposal, string?> decide)
    {
        if (await db.Proposals.FindAsync([proposalId], cancellation) is not { } proposal || proposal.WorkspaceId != workspaceId)
        {
            return (ProposalAnswer.Refused(ProposalRefusal.NotFound, "The Workspace has no such proposal."), []);
        }

        if (decide(proposal) is { } problem)
        {
            return (ProposalAnswer.Refused(ProposalRefusal.Invalid, problem), []);
        }

        var messages = new OutgoingMessages();
        if (proposal.LeavingTheInbox is { } leaving)
        {
            messages.Add(leaving);
        }

        return (ProposalAnswer.Done, messages);
    }
}
