using Sofa.Contracts.Knowledge;

namespace Sofa.AppGateway.Knowledge;

public sealed record ProposalEdit(ProposedDecision? Decision, ProposedTerm? Term);
