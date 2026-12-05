using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class StacksFlowTests : TestRoots
{
    private static (WorkItem Lower, WorkItem Upper) StackOfTwo(FlowOfAProject? lowersFlow = null)
    {
        var lower = InValidate(Root(4), lowersFlow ?? Gated);
        var upper = BuiltOn(9, Gated, lower);
        Showcase(upper, Gated);
        return (lower, upper);
    }

    private static IReadOnlyList<FlowStep> StepsOf(StackDecision decision, WorkItem workItem) =>
        decision.Taken.Single(t => t.WorkItem == workItem).Steps;

    [Fact]
    public void Accepting_an_Autonomous_Request_waiting_Blocked_in_Validate_accepts_the_Stack_below_it_and_checks_it_again()
    {
        var lower = InValidate(Root(4), Gated);
        var upper = BuiltOn(9, Autonomous, lower);
        Showcase(upper, Autonomous);

        var accepted = StackAccept.Accept(upper, [lower], Head, Bo, Later);
        var heard = upper.Blocks.Hear(AsBlockers(lower), false, Autonomous, Later);

        Assert.Null(accepted.Refusal);
        Assert.Equal(("WEB-9", WorkItemState.AwaitsTheStack), (lower.AcceptedWith, lower.State));
        Assert.Contains(new CheckTheBlockers(), StepsOf(accepted, upper));
        Assert.Equal([new QueueToMerge(IntoMain, Head)], heard);
    }

    [Fact]
    public void Accepting_the_upper_Request_of_a_Stack_accepts_each_unaccepted_Request_below_it_by_the_same_Accept()
    {
        var (lower, upper) = StackOfTwo();

        var accepted = StackAccept.Accept(upper, [lower], Head, Bo, Later);

        Assert.Null(accepted.Refusal);
        Assert.Equal((WorkItemState.AwaitsTheStack, "WEB-9"), (lower.State, lower.AcceptedWith));
        Assert.Equal(new AcceptDetails(Head, Bo, null, Later, "WEB-9"), lower.Validate.Accept);
        Assert.Null(lower.Waiting);
        Assert.Contains(new ReportValidation(ValidationReportKind.Accepted, Head, Bo, "WEB-9"), StepsOf(accepted, lower));
        Assert.Contains(StepsOf(accepted, lower), s => s is FlowStep.StopAwaiting);
        Assert.Equal((WorkItemState.Blocked, WaitKind.AcceptedToMerge), (upper.State, upper.WaitingFor));
        Assert.Equal("Accepted at aaaaaaa: Sofa merges it into the main branch with WEB-4, below it in its Stack, in one merge. The Accept can be withdrawn until its merge starts.",
            upper.WaitingBecause);
        Assert.Contains(new CloseTheIssueOnMerge(IntoMain, lower.Request), StepsOf(accepted, upper));
        Assert.Contains(new CheckTheBlockers(), StepsOf(accepted, upper));
    }

    [Fact]
    public void The_upper_Request_queues_its_merge_alone_once_every_Request_below_it_is_merged_or_accepted_with_it()
    {
        var (lower, upper) = StackOfTwo();
        StackAccept.Accept(upper, [lower], Head, Bo, Later);

        var heard = upper.Blocks.Hear(AsBlockers(lower), false, Gated, Later);

        Assert.Equal([new QueueToMerge(IntoMain, Head)], heard);
        Assert.Equal(WorkItemState.QueuedToMerge, upper.State);
    }

    [Fact]
    public void Accepting_the_top_of_a_Stack_of_three_accepts_both_below_it_and_waits_for_neither_to_merge()
    {
        var bottom = InValidate(Root(3), Gated);
        var middle = BuiltOn(4, Gated, bottom);
        Showcase(middle, Gated);
        var top = BuiltOn(9, Gated, middle);
        Showcase(top, Gated);

        var accepted = StackAccept.Accept(top, [middle, bottom], Head, Bo, Later);
        var heard = top.Blocks.Hear(AsBlockers(middle, bottom), false, Gated, Later);

        Assert.Null(accepted.Refusal);
        Assert.Equal(("WEB-9", "WEB-9"), (middle.AcceptedWith, bottom.AcceptedWith));
        Assert.Equal([new QueueToMerge(IntoMain, Head)], heard);
        Assert.Empty(middle.Blocks.Hear(AsBlockers(bottom), false, Gated, Later));
    }

    [Fact]
    public void A_Request_below_accepted_on_its_own_keeps_its_Accept_and_merges_first_while_the_upper_waits_for_it()
    {
        var (lower, upper) = StackOfTwo();
        lower.Validate.AcceptAt(Head, Ada, Now);

        var accepted = StackAccept.Accept(upper, [lower], Head, Bo, Later);
        var whileItWaits = upper.Blocks.Hear(AsBlockers(lower), false, Gated, Later);

        Assert.Null(accepted.Refusal);
        Assert.Equal((WorkItemState.QueuedToMerge, null, Ada), (lower.State, lower.AcceptedWith, lower.AcceptedByUserId));
        Assert.DoesNotContain(accepted.Taken, t => t.WorkItem == lower);
        Assert.Equal("Accepted at aaaaaaa: Sofa merges it into the main branch once every Request blocking it has merged. The Accept can be withdrawn until its merge starts.",
            upper.WaitingBecause);
        Assert.Empty(whileItWaits);
    }

    [Fact]
    public void Accepting_a_Request_whose_Stack_has_one_below_not_yet_waiting_for_Validation_is_refused()
    {
        var (lower, upper) = StackOfTwo();
        lower.Showcase.HearHead(new string('b', 40), Gated, Now);

        var stillAccepted = StackAccept.Accept(upper, [lower], Head, Bo, Later);

        Assert.Equal("WEB-9 can't be accepted yet: WEB-4, below it in its Stack, doesn't wait for Validation.", stillAccepted.Refusal);
        Assert.Null(lower.Validate.Accept);
    }

    [Fact]
    public void A_Request_accepted_with_the_one_above_it_is_neither_accepted_again_nor_withdrawn_on_its_own()
    {
        var (lower, upper) = StackOfTwo();
        StackAccept.Accept(upper, [lower], Head, Bo, Later);

        Assert.Equal("WEB-4 is already accepted.", lower.Validate.AcceptAt(Head, Ada, Later).Refusal);
        Assert.Equal("WEB-4 was accepted with WEB-9: withdraw WEB-9's Accept to withdraw it.", lower.Validate.Withdraw(Ada, Gated, Later).Refusal);
    }

    [Fact]
    public void Withdrawing_the_upper_Requests_Accept_has_each_Request_accepted_with_it_wait_for_Validation_again()
    {
        var (lower, upper) = StackOfTwo();
        StackAccept.Accept(upper, [lower], Head, Bo, Later);

        var withdrawn = upper.Validate.Withdraw(Bo, Gated, Later);
        var heard = lower.Validate.HearItsStack(upper, Gated, Later);

        Assert.Contains(new CheckTheStack(), withdrawn.Steps);
        Assert.Equal((WorkItemState.AwaitsValidation, WaitKind.Validation, null), (lower.State, lower.WaitingFor, lower.AcceptedWith));
        Assert.Null(lower.Validate.Accept);
        Assert.Contains(new ReportValidation(ValidationReportKind.Withdrawn, Head, Bo, "WEB-9"), heard);
    }

    [Fact]
    public void An_upper_Accept_voided_by_its_moved_head_has_each_Request_accepted_with_it_wait_for_Validation_again()
    {
        var (lower, upper) = StackOfTwo();
        StackAccept.Accept(upper, [lower], Head, Bo, Later);

        var moved = upper.Showcase.HearHead(new string('b', 40), Gated, Later);
        lower.Validate.HearItsStack(upper, Gated, Later);

        Assert.Contains(new CheckTheStack(), moved);
        Assert.Equal(WorkItemState.AwaitsValidation, lower.State);
    }

    [Fact]
    public void The_upper_Requests_merge_finishes_each_Request_accepted_with_it_Accepted_and_closes_its_pull_request_naming_the_merge()
    {
        var (lower, upper) = StackOfTwo();
        StackAccept.Accept(upper, [lower], Head, Bo, Later);
        upper.Blocks.Hear(AsBlockers(lower), false, Gated, Later);

        var merged = upper.Merge.HearPullRequest(Merged, Later);
        var heard = lower.Validate.HearItsStack(upper, Gated, Later);

        Assert.Contains(new CheckTheStack(), merged);
        Assert.Equal((WorkItemState.Done, ValidationStanding.Accepted, Later), (lower.State, lower.Validation, lower.DoneAt));
        Assert.Equal(Bo, lower.AcceptedByUserId);
        Assert.Equal([new ReachMainBranch(), new ReportMerged(Merged), new CloseAsMergedWith("WEB-9", Merged)], heard);
    }

    [Fact]
    public void A_Request_hears_nothing_of_its_Stack_while_the_Accept_it_was_given_with_still_waits_for_its_merge()
    {
        var (lower, upper) = StackOfTwo();
        StackAccept.Accept(upper, [lower], Head, Bo, Later);

        Assert.Empty(lower.Validate.HearItsStack(upper, Gated, Later));
        Assert.Equal(WorkItemState.AwaitsTheStack, lower.State);
    }

    [Fact]
    public void Accepting_the_lower_Request_of_a_Stack_merges_it_alone_and_the_upper_keeps_waiting_for_its_own_Validation()
    {
        var (lower, upper) = StackOfTwo();

        var accepted = StackAccept.Accept(lower, [], Head, Bo, Later);
        lower.Merge.HearPullRequest(Merged, Later);
        var heard = upper.Blocks.Hear(AsBlockers(lower), false, Gated, Later);

        Assert.Contains(new QueueToMerge(IntoMain, Head), StepsOf(accepted, lower));
        Assert.Empty(heard);
        Assert.Equal((WorkItemState.AwaitsValidation, WaitKind.Validation), (upper.State, upper.WaitingFor));
        Assert.Null(upper.Validate.Accept);
    }

    [Fact]
    public void A_Requests_Stack_holds_every_Request_below_it_directly_or_through_others_and_every_one_above_it()
    {
        var bottom = MergedRoot(3);
        var middle = Root(4, bottom);
        var top = Root(9, middle);
        var aside = Root(6);
        WorkItem[] roots = [top, aside, middle, bottom];

        Assert.Equal(["WEB-3", "WEB-4"], RequestStacks.Below(top, roots).Select(w => w.Key));
        Assert.Equal(["WEB-4", "WEB-9"], RequestStacks.Above(bottom, roots).Select(w => w.Key));
        Assert.Empty(RequestStacks.Below(aside, roots));
        Assert.Empty(RequestStacks.Above(top, roots));
    }
}
