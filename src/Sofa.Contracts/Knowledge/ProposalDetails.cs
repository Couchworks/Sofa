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
    DateTimeOffset ProposedAt,
    bool WaitsAtTheGate = false,
    bool Edited = false,
    Guid? DecidedByUserId = null,
    DateTimeOffset? DecidedAt = null)
{
    public string Title => Decision?.Title ?? Term!.Name;
}
