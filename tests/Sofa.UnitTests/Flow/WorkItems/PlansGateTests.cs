using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class PlansGateTests : TestWorkItems
{
    private static readonly IReadOnlyList<Guid> HeldBack = [Guid.NewGuid()];

    [Fact]
    public void Approving_the_plan_tells_which_proposals_the_User_held_back()
    {
        var workItem = Planned(WithoutAReview);
        var planRun = workItem.PhaseEnds.Single(e => e.Phase == PhaseName.Plan).RunId;

        var decision = workItem.Approve(PhaseName.Plan, Ada, Now, WithoutAReview, HeldBack);

        Assert.Null(decision.Refusal);
        Assert.Contains(new LeaveThePlansGate(planRun, PlanGateOutcome.Approved, Ada, HeldBack), decision.Steps);
    }

    [Fact]
    public void Sending_the_plan_back_leaves_its_proposals_to_the_Inbox()
    {
        var workItem = Planned(WithoutAReview);
        var planRun = workItem.PhaseEnds.Single(e => e.Phase == PhaseName.Plan).RunId;

        var decision = workItem.SendBack(PhaseName.Plan, Ada, "Keep the filter in the address.", WithoutAReview, Now);

        Assert.Equal((planRun, PlanGateOutcome.SentBack, (Guid?)Ada, 0), LeavingIn(decision.Steps));
    }

    [Fact]
    public void A_plan_whose_Gate_isnt_Approve_goes_on_and_leaves_its_proposals_to_the_Inbox()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "small"), TheDefaultFlow, Now);
        var planRun = UnderWay(workItem);

        var steps = workItem.HearRunEnded(Finishing(workItem, "planned"), TheDefaultFlow, Now);

        Assert.Equal((planRun, PlanGateOutcome.WentOn, (Guid?)null, 0), LeavingIn(steps));
    }

    [Fact]
    public void Approving_the_Spec_or_a_plan_left_Unverified_leaves_no_Gate_of_a_plan()
    {
        var specApproved = StartedOnTheFullTrack();
        specApproved.HearRunEnded(Finishing(specApproved, "specified"), TheDefaultFlow, Now);
        var unverified = ImplementedOnTheSmallTrack();

        var spec = specApproved.Approve(PhaseName.Spec, Ada, Now, TheDefaultFlow, HeldBack);
        var lookedAt = unverified.Approve(PhaseName.Plan, Ada, Now, TheDefaultFlow, HeldBack);

        Assert.DoesNotContain(spec.Steps, step => step is LeaveThePlansGate);
        Assert.DoesNotContain(lookedAt.Steps, step => step is LeaveThePlansGate);
    }

    private static (Guid RunId, PlanGateOutcome Outcome, Guid? ByUserId, int HeldBack) LeavingIn(IEnumerable<FlowStep> steps) =>
        steps.OfType<LeaveThePlansGate>().Select(l => (l.RunId, l.Outcome, l.ByUserId, l.HeldBack.Count)).Single();
}
