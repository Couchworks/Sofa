namespace Sofa.Contracts.Knowledge;

public sealed record AcceptProposal(Guid WorkspaceId, Guid ProposalId, Guid ByUserId, ProposedDecision? EditedDecision = null, ProposedTerm? EditedTerm = null);
