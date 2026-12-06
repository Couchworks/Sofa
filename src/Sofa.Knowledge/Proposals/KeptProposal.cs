using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;

namespace Sofa.Knowledge.Proposals;

public sealed class KeptProposal
{
    public required Guid Id { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required Guid ProjectId { get; init; }

    public required Guid WorkItemId { get; init; }

    public string? WorkItemKey { get; init; }

    public required Guid RunId { get; init; }

    public required PhaseName Phase { get; init; }

    public required int Place { get; init; }

    public ProposedDecision? Decision { get; init; }

    public ProposedTerm? Term { get; init; }

    public ProposalState State { get; private set; } = ProposalState.Proposed;

    public string? Reason { get; private set; }

    public string? PullRequestUrl { get; private set; }

    public required DateTimeOffset ProposedAt { get; init; }

    public ProposalDetails Details =>
        new(Id, WorkItemId, WorkItemKey, RunId, Phase, Place, Decision, Term, State, Reason, PullRequestUrl, ProposedAt);

    public static IReadOnlyList<KeptProposal> AllOf(RunEnded ended, DateTimeOffset now)
    {
        if (ended is not { State: RunState.Finished, ProjectId: { } projectId, Proposals: { } proposals })
        {
            return [];
        }

        var decisions = proposals.DecisionsProposed.Select((decision, at) => Proposed(ended, projectId, at + 1, now, decision, null));
        var terms = proposals.TermsProposed.Select((term, at) => Proposed(ended, projectId, proposals.DecisionsProposed.Count + at + 1, now, null, term));
        return [.. decisions, .. terms];
    }

    private static KeptProposal Proposed(RunEnded ended, Guid projectId, int place, DateTimeOffset now, ProposedDecision? decision, ProposedTerm? term) => new()
    {
        Id = Guid.CreateVersion7(now),
        WorkspaceId = ended.WorkspaceId,
        ProjectId = projectId,
        WorkItemId = ended.WorkItemId,
        WorkItemKey = ended.WorkItemKey,
        RunId = ended.RunId,
        Phase = ended.Phase,
        Place = place,
        Decision = decision,
        Term = term,
        ProposedAt = now,
    };
}
