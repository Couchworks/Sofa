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
}
