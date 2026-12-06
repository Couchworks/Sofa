using Sofa.AgentGateway.WorkItems;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;
using static Sofa.UnitTests.Contracts.Knowledge.ProposalRulesTests;

namespace Sofa.UnitTests.AgentGateway.WorkItems;

public class ProposalsTextTests
{
    private static ProposalDetails Proposal(PhaseName phase, ProposedDecision? decision, ProposedTerm? term, ProposalState state, string? reason = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "DEMO-1", Guid.NewGuid(), phase, 1, decision, term, state, reason, null, DateTimeOffset.UnixEpoch);

    [Fact]
    public void It_lists_the_Work_Items_proposals_with_their_state_and_any_reason()
    {
        var term = Proposal(PhaseName.Spec, null, SavedFilter, ProposalState.Proposed);
        var named = Proposal(PhaseName.Plan, SavedFiltersInStorage with { Title = "A saved filter is named by the User" }, null, ProposalState.Rejected,
            "A name is asked only once two are saved.");
        var published = Proposal(PhaseName.Plan, SavedFiltersInStorage, null, ProposalState.Published) with
        {
            PullRequestUrl = "https://github.com/acme/demo/pull/41",
        };

        var text = ProposalsText.Of(new ProposalsRead.Kept([term, named, published]));

        Assert.Contains("## Decisions and Terms it proposed", text);
        Assert.Contains($"### Term \"Saved filter\", proposed in the Spec Phase by Run {term.RunId}\n\nA Filter a User named to pick again.\n\n*Proposed: no User has accepted or rejected it yet.*", text);
        Assert.Contains("### Decision \"A saved filter is named by the User\", proposed in the Plan Phase", text);
        Assert.Contains("*Rejected:* A name is asked only once two are saved.", text);
        Assert.Contains("*Published* in https://github.com/acme/demo/pull/41.", text);
    }

    [Fact]
    public void A_proposal_accepted_says_whether_a_User_edited_it_first()
    {
        var asProposed = Proposal(PhaseName.Plan, SavedFiltersInStorage, null, ProposalState.Accepted);
        var edited = Proposal(PhaseName.Spec, null, SavedFilter, ProposalState.Accepted) with { Edited = true };

        var text = ProposalsText.Of(new ProposalsRead.Kept([asProposed, edited]));

        Assert.Contains("Keep saved filters in local storage.\n\n*Accepted*, and waiting to be Published.", text);
        Assert.Contains("A Filter a User named to pick again.\n\n*Accepted* as a User edited it, and waiting to be Published.", text);
    }

    [Fact]
    public void A_Work_Item_with_no_proposals_has_no_section_for_them_and_one_whose_proposals_couldnt_be_read_says_so()
    {
        var none = ProposalsText.Of(new ProposalsRead.Kept([]));
        var unread = ProposalsText.Of(new ProposalsRead.Unread("Knowledge couldn't be reached."));

        Assert.Equal("", none);
        Assert.Equal("", ProposalsText.Of(null));
        Assert.Contains("## Decisions and Terms it proposed\n\n*Sofa couldn't read its proposals now: Knowledge couldn't be reached.*", unread);
    }
}
