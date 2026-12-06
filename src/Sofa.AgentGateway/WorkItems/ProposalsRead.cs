using Sofa.Contracts.Knowledge;

namespace Sofa.AgentGateway.WorkItems;

public abstract record ProposalsRead
{
    public sealed record Kept(IReadOnlyList<ProposalDetails> Proposals) : ProposalsRead;

    public sealed record Unread(string Why) : ProposalsRead;
}
