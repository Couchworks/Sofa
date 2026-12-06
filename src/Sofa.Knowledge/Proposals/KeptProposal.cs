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

    public ProposedDecision? Decision { get; private set; }

    public ProposedTerm? Term { get; private set; }

    public ProposalState State { get; private set; } = ProposalState.Proposed;

    public string? Reason { get; private set; }

    public string? PullRequestUrl { get; private set; }

    public required DateTimeOffset ProposedAt { get; init; }

    public bool WaitsAtTheGate { get; private set; }

    public DateTimeOffset? InTheInboxSince { get; private set; }

    public bool Edited { get; private set; }

    public Guid? DecidedByUserId { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public Guid? PublishId { get; private set; }

    public string Heading => Decision is { } decision ? $"Decision: {decision.Title}" : $"Term: {Term!.Name}";

    public int OpenFirst => State switch
    {
        ProposalState.Proposed => 0,
        ProposalState.Accepted => 1,
        ProposalState.Published => 2,
        _ => 3,
    };

    public ProposalDetails Details =>
        new(Id, WorkItemId, WorkItemKey, RunId, Phase, Place, Decision, Term, State, Reason, PullRequestUrl, ProposedAt,
            WaitsAtTheGate, Edited, DecidedByUserId, DecidedAt);

    public ProposalNoLongerAwaitsUser? LeavingTheInbox =>
        InTheInboxSince is not null && State != ProposalState.Proposed ? new(Id, WorkspaceId, DecidedAt!.Value) : null;

    public ProposalAwaitsUser? ToTheInbox(string projectKey, DateTimeOffset now)
    {
        WaitsAtTheGate = false;
        if (State != ProposalState.Proposed || InTheInboxSince is not null)
        {
            return null;
        }

        InTheInboxSince = now;
        return new ProposalAwaitsUser(Id, WorkspaceId, ProjectId, projectKey, WorkItemKey ?? "", Heading, now);
    }

    public ProposalAwaitsUser? LeaveTheGate(PlanLeftItsGate left, string projectKey)
    {
        if (left is { Outcome: PlanGateOutcome.Approved, ByUserId: { } approvedBy } && !left.HeldBack.Contains(Id) && State == ProposalState.Proposed)
        {
            Decide(ProposalState.Accepted, approvedBy, left.At);
            return null;
        }

        return ToTheInbox(projectKey, left.At);
    }

    public string? Accept(Guid byUserId, DateTimeOffset now, ProposedDecision? editedDecision, ProposedTerm? editedTerm)
    {
        if ((ProblemDecidingIt ?? ProblemWithTheEdit(editedDecision, editedTerm)) is { } problem)
        {
            return problem;
        }

        if (editedDecision is not null || editedTerm is not null)
        {
            var edited = ProposalRules.Trimmed(Edit(editedDecision, editedTerm));
            Decision = edited.Decisions?.SingleOrDefault();
            Term = edited.Terms?.SingleOrDefault();
            Edited = true;
        }

        Decide(ProposalState.Accepted, byUserId, now);
        return null;
    }

    public string? Reject(Guid byUserId, string reason, DateTimeOffset now)
    {
        if (ProblemDecidingIt is { } problem)
        {
            return problem;
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > ProposalRules.LongestText)
        {
            return $"Rejecting a proposal takes a reason, of 1 to {ProposalRules.LongestText} characters.";
        }

        Reason = reason.Trim();
        Decide(ProposalState.Rejected, byUserId, now);
        return null;
    }

    public void PublishWith(Guid publishId) => PublishId = publishId;

    public void PublishingIn(string? pullRequestUrl)
    {
        if (State == ProposalState.Accepted)
        {
            PullRequestUrl = pullRequestUrl;
        }
    }

    public void Published(string pullRequestUrl)
    {
        if (State == ProposalState.Accepted)
        {
            (State, PullRequestUrl) = (ProposalState.Published, pullRequestUrl);
        }
    }

    private string? ProblemDecidingIt => State == ProposalState.Proposed ? null : $"{Heading} is already {State.ToString().ToLowerInvariant()}.";

    private string? ProblemWithTheEdit(ProposedDecision? editedDecision, ProposedTerm? editedTerm) =>
        (Decision, editedDecision, editedTerm) switch
        {
            (_, null, null) => null,
            (null, not null, _) or (null, _, null) => "A Term is edited as a Term.",
            (not null, null, _) or (not null, _, not null) => "A decision is edited as a decision.",
            _ => ProposalRules.ProblemWith(Edit(editedDecision, editedTerm)),
        };

    private static Sofa.Contracts.Knowledge.Proposals Edit(ProposedDecision? editedDecision, ProposedTerm? editedTerm) =>
        new(editedDecision is null ? null : [editedDecision], editedTerm is null ? null : [editedTerm]);

    private void Decide(ProposalState state, Guid byUserId, DateTimeOffset at)
    {
        State = state;
        DecidedByUserId = byUserId;
        DecidedAt = at;
        WaitsAtTheGate = false;
    }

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
        WaitsAtTheGate = ended.Phase == PhaseName.Plan,
    };
}
