using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Knowledge;

public sealed record ProposalDetails(
    Guid Id,
    Guid WorkItemId,
    string? WorkItemKey,
    Guid RunId,
    PhaseName Phase,
    int Place,
    ProposedDecision? Decision,
    ProposedTerm? Term,
    ProposalState State,
    string? Reason,
    string? PullRequestUrl,
    DateTimeOffset ProposedAt)
{
    public string Title => Decision?.Title ?? Term!.Name;
}
