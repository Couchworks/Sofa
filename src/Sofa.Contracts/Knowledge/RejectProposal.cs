namespace Sofa.Contracts.Knowledge;

public sealed record RejectProposal(Guid WorkspaceId, Guid ProposalId, Guid ByUserId, string Reason);
