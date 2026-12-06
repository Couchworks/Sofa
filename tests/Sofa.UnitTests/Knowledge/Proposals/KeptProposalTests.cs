using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;
using Sofa.Knowledge.Proposals;
using static Sofa.UnitTests.Contracts.Knowledge.ProposalRulesTests;

namespace Sofa.UnitTests.Knowledge.Proposals;

public class KeptProposalTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private static RunEnded Ended(RunState state = RunState.Finished, Sofa.Contracts.Knowledge.Proposals? proposals = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), PhaseName.Plan, state, null, null, null, "planned", null,
            ProjectId: Guid.NewGuid(), WorkItemKey: "WEB-18", Proposals: proposals);

    [Fact]
    public void Each_decision_and_Term_a_finished_Run_proposed_is_kept_as_proposed_with_its_Work_Item_and_Run_decisions_first()
    {
        var ended = Ended(proposals: new([SavedFiltersInStorage, SavedFiltersInStorage with { Title = "A saved filter is named by the User" }], [SavedFilter]));

        var kept = KeptProposal.AllOf(ended, Now);

        Assert.Equal(["Saved filters live in the browser's storage", "A saved filter is named by the User", "Saved filter"], kept.Select(p => p.Details.Title));
        Assert.Equal([1, 2, 3], kept.Select(p => p.Place));
        Assert.All(kept, p =>
        {
            Assert.Equal((ended.WorkspaceId, ended.ProjectId!.Value, ended.WorkItemId, "WEB-18", ended.RunId, PhaseName.Plan, ProposalState.Proposed, Now),
                (p.WorkspaceId, p.ProjectId, p.WorkItemId, p.WorkItemKey, p.RunId, p.Phase, p.State, p.ProposedAt));
            Assert.Null(p.Reason);
            Assert.Null(p.PullRequestUrl);
        });
        Assert.Equal(SavedFiltersInStorage, kept[0].Details.Decision);
        Assert.Equal(SavedFilter, kept[2].Details.Term);
        Assert.Null(kept[2].Details.Decision);
    }

    [Fact]
    public void A_Run_that_proposed_nothing_or_did_not_finish_leaves_nothing_to_keep()
    {
        Assert.Empty(KeptProposal.AllOf(Ended(), Now));
        Assert.Empty(KeptProposal.AllOf(Ended(RunState.Failed, new(Terms: [SavedFilter])), Now));
        Assert.Empty(KeptProposal.AllOf(Ended(proposals: new(Terms: [SavedFilter])) with { ProjectId = null }, Now));
    }

    private static readonly DateTimeOffset Later = Now.AddMinutes(5);
    private static readonly Guid Ada = Guid.NewGuid();

    private static KeptProposal Proposed(PhaseName phase, ProposedDecision? decision = null, ProposedTerm? term = null) =>
        Assert.Single(KeptProposal.AllOf(
            new RunEnded(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), phase, RunState.Finished, null, null, null, "planned", null,
                ProjectId: Guid.NewGuid(), WorkItemKey: "WEB-18",
                Proposals: decision is null ? new(Terms: [term ?? SavedFilter]) : new(Decisions: [decision])),
            Now));

    private static PlanLeftItsGate Left(KeptProposal proposal, PlanGateOutcome outcome, params Guid[] heldBack) =>
        new(proposal.WorkspaceId, proposal.WorkItemId, proposal.RunId, outcome, outcome == PlanGateOutcome.WentOn ? null : Ada, heldBack, Later);

    [Fact]
    public void A_plans_proposals_wait_at_its_Gate_and_a_Specs_go_to_the_Inbox()
    {
        var ofThePlan = Proposed(PhaseName.Plan, SavedFiltersInStorage);
        var ofTheSpec = Proposed(PhaseName.Spec);

        Assert.True(ofThePlan.WaitsAtTheGate);
        Assert.False(ofTheSpec.WaitsAtTheGate);
    }

    [Fact]
    public void A_proposal_enters_the_Inbox_once_with_its_Work_Item_and_heading()
    {
        var proposal = Proposed(PhaseName.Spec);

        var awaits = proposal.ToTheInbox("WEB", Later);
        var again = proposal.ToTheInbox("WEB", Later.AddMinutes(1));

        Assert.Equal(new ProposalAwaitsUser(proposal.Id, proposal.WorkspaceId, proposal.ProjectId, "WEB", "WEB-18", "Term: Saved filter", Later), awaits);
        Assert.Null(again);
        Assert.Equal(Later, proposal.InTheInboxSince);
    }

    [Fact]
    public void Approving_the_plan_accepts_a_proposal_left_ticked_for_the_User_who_approved()
    {
        var proposal = Proposed(PhaseName.Plan, SavedFiltersInStorage);

        var awaits = proposal.LeaveTheGate(Left(proposal, PlanGateOutcome.Approved), "WEB");

        Assert.Null(awaits);
        Assert.Equal((ProposalState.Accepted, (Guid?)Ada, (DateTimeOffset?)Later, false, false),
            (proposal.State, proposal.DecidedByUserId, proposal.DecidedAt, proposal.WaitsAtTheGate, proposal.Edited));
        Assert.Null(proposal.InTheInboxSince);
    }

    [Theory]
    [InlineData(PlanGateOutcome.Approved)]
    [InlineData(PlanGateOutcome.SentBack)]
    [InlineData(PlanGateOutcome.WentOn)]
    public void A_proposal_held_back_or_of_a_plan_sent_back_or_gone_on_without_approval_stays_proposed_in_the_Inbox(PlanGateOutcome outcome)
    {
        var proposal = Proposed(PhaseName.Plan, SavedFiltersInStorage);

        var awaits = proposal.LeaveTheGate(Left(proposal, outcome, proposal.Id), "WEB");

        Assert.Equal((proposal.Id, "Decision: Saved filters live in the browser's storage"), (awaits!.ProposalId, awaits.Heading));
        Assert.Equal((ProposalState.Proposed, false), (proposal.State, proposal.WaitsAtTheGate));
        Assert.Null(proposal.DecidedByUserId);
    }

    [Fact]
    public void A_proposal_accepted_as_proposed_keeps_its_text()
    {
        var proposal = Proposed(PhaseName.Spec);

        var problem = proposal.Accept(Ada, Later, null, null);

        Assert.Null(problem);
        Assert.Equal((ProposalState.Accepted, (Guid?)Ada, false, SavedFilter), (proposal.State, proposal.DecidedByUserId, proposal.Edited, proposal.Term));
    }

    [Fact]
    public void A_proposal_edited_and_accepted_keeps_the_edit_trimmed()
    {
        var term = Proposed(PhaseName.Spec);
        var decision = Proposed(PhaseName.Plan, SavedFiltersInStorage);

        term.Accept(Ada, Later, null, SavedFilter with { Definition = " A Filter a User named, kept to pick again. " });
        decision.Accept(Ada, Later, SavedFiltersInStorage with { Title = "Saved filters live in local storage " }, null);

        Assert.Equal((ProposalState.Accepted, true, "A Filter a User named, kept to pick again."), (term.State, term.Edited, term.Term!.Definition));
        Assert.Equal((true, "Saved filters live in local storage", false), (decision.Edited, decision.Decision!.Title, decision.WaitsAtTheGate));
    }

    [Fact]
    public void An_edit_is_of_the_same_kind_and_whole()
    {
        var term = Proposed(PhaseName.Spec);
        var decision = Proposed(PhaseName.Plan, SavedFiltersInStorage);

        Assert.Equal("A Term is edited as a Term.", term.Accept(Ada, Later, SavedFiltersInStorage, null));
        Assert.Equal("A decision is edited as a decision.", decision.Accept(Ada, Later, null, SavedFilter));
        Assert.Equal("Decision 1 needs its context, of 1 to 10000 characters of Markdown.",
            decision.Accept(Ada, Later, SavedFiltersInStorage with { Context = " " }, null));
        Assert.Equal((ProposalState.Proposed, ProposalState.Proposed), (term.State, decision.State));
    }

    [Fact]
    public void A_rejection_keeps_its_reason_trimmed_and_needs_one()
    {
        var proposal = Proposed(PhaseName.Plan, SavedFiltersInStorage);

        var withoutAReason = proposal.Reject(Ada, "  ", Later);
        var rejected = proposal.Reject(Ada, " A name is asked only once two are saved. ", Later);

        Assert.Equal("Rejecting a proposal takes a reason, of 1 to 10000 characters.", withoutAReason);
        Assert.Null(rejected);
        Assert.Equal((ProposalState.Rejected, "A name is asked only once two are saved.", (Guid?)Ada, false),
            (proposal.State, proposal.Reason, proposal.DecidedByUserId, proposal.WaitsAtTheGate));
    }

    [Fact]
    public void Only_a_proposal_still_open_is_accepted_or_rejected()
    {
        var proposal = Proposed(PhaseName.Spec);
        proposal.Reject(Ada, "Not a Term of ours.", Now);

        Assert.Equal("Term: Saved filter is already rejected.", proposal.Accept(Ada, Later, null, null));
        Assert.Equal("Term: Saved filter is already rejected.", proposal.Reject(Ada, "Again.", Later));
        Assert.Equal("Not a Term of ours.", proposal.Reason);
    }

    [Fact]
    public void A_proposal_settled_leaves_the_Inbox_only_if_it_was_in_it()
    {
        var inTheInbox = Proposed(PhaseName.Spec);
        inTheInbox.ToTheInbox("WEB", Now);
        var atTheGate = Proposed(PhaseName.Plan, SavedFiltersInStorage);

        inTheInbox.Accept(Ada, Later, null, null);
        atTheGate.Accept(Ada, Later, null, null);

        Assert.Equal(new ProposalNoLongerAwaitsUser(inTheInbox.Id, inTheInbox.WorkspaceId, Later), inTheInbox.LeavingTheInbox);
        Assert.Null(atTheGate.LeavingTheInbox);
    }

    [Fact]
    public void Open_proposals_come_first_then_those_accepted_Published_and_rejected()
    {
        var proposed = Proposed(PhaseName.Spec);
        var accepted = Proposed(PhaseName.Spec);
        accepted.Accept(Ada, Later, null, null);
        var rejected = Proposed(PhaseName.Spec);
        rejected.Reject(Ada, "Not a Term of ours.", Later);

        Assert.Equal([proposed, accepted, rejected], new[] { rejected, accepted, proposed }.OrderBy(p => p.OpenFirst));
    }
}
