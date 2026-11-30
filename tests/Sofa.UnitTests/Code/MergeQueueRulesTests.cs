using Sofa.Code.GitHub;
using Sofa.Code.MergeQueue;

namespace Sofa.UnitTests.Code;

public class MergeQueueRulesTests
{
    private const string Head = "4444444444444444444444444444444444444444";
    private const string MovedHead = "5555555555555555555555555555555555555555";
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    public static QueuedMerge Queued(string into, DateTimeOffset? queuedAt = null, DateTimeOffset? mergingSince = null, long number = 7) => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        ConnectionId = Guid.NewGuid(),
        Repository = "acme/demo",
        Number = number,
        WorkItemKey = $"DEMO-{number}",
        IntoBranch = into,
        ExpectedHead = Head,
        QueuedAt = queuedAt ?? Now,
        MergingSince = mergingSince,
    };

    private static PullRequestOnGitHub Read(
        string state = "open", bool merged = false, string head = Head, bool? mergeable = true, string into = "sofa/DEMO-1") =>
        new(7, "DEMO-7: A child", "https://github.com/acme/demo/pull/7", state, merged, new BranchOnGitHub("sofa/DEMO-7", null, head),
            new BranchOnGitHub(into, null), Now, null, mergeable, merged ? "6666666666666666666666666666666666666666" : null);

    [Fact]
    public void The_next_to_merge_into_a_branch_is_the_first_queued_and_none_while_one_merges()
    {
        var first = Queued("sofa/DEMO-1", Now.AddMinutes(-2), number: 2);
        var second = Queued("sofa/DEMO-1", Now.AddMinutes(-1), number: 3);

        Assert.Same(first, MergeQueueRules.NextToMerge([second, first]));
        Assert.Null(MergeQueueRules.NextToMerge([second, Queued("sofa/DEMO-1", Now.AddMinutes(-3), mergingSince: Now, number: 4)]));
        Assert.Null(MergeQueueRules.NextToMerge([]));
    }

    [Fact]
    public void A_merge_is_judged_by_the_pull_request_as_GitHub_reads_it()
    {
        var merging = Queued("sofa/DEMO-1", mergingSince: Now);

        Assert.Equal(MergeOutcome.Merged, MergeQueueRules.OutcomeOf(merging, Read(state: "closed", merged: true), checks: 1));
        Assert.Equal(MergeOutcome.HeadMoved, MergeQueueRules.OutcomeOf(merging, Read(head: MovedHead), checks: 1));
        Assert.Equal(MergeOutcome.Conflicting, MergeQueueRules.OutcomeOf(merging, Read(mergeable: false), checks: 1));
        Assert.Equal(MergeOutcome.StillMerging, MergeQueueRules.OutcomeOf(merging, Read(), checks: 1));
        Assert.Equal(MergeOutcome.StillMerging, MergeQueueRules.OutcomeOf(merging, Read(mergeable: null), checks: 1));
        Assert.Equal(MergeOutcome.NotMerged, MergeQueueRules.OutcomeOf(merging, Read(state: "closed"), checks: 1));
        Assert.Equal(MergeOutcome.NotMerged, MergeQueueRules.OutcomeOf(merging, Read(into: "main"), checks: 1));
        Assert.Equal(MergeOutcome.NotMerged, MergeQueueRules.OutcomeOf(merging, null, checks: 1));
    }

    [Fact]
    public void A_merge_GitHub_neither_makes_nor_refuses_is_given_up_after_its_last_check()
    {
        var merging = Queued("sofa/DEMO-1", mergingSince: Now);

        Assert.Equal(MergeOutcome.StillMerging, MergeQueueRules.OutcomeOf(merging, Read(), checks: MergeQueueRules.MostChecks - 1));
        Assert.Equal(MergeOutcome.NotMerged, MergeQueueRules.OutcomeOf(merging, Read(), checks: MergeQueueRules.MostChecks));
    }

    [Fact]
    public void A_pull_request_is_queued_only_into_the_branch_it_goes_into_and_while_open()
    {
        Assert.Null(MergeQueueRules.ProblemQueueing("sofa/DEMO-1", Read()));
        Assert.Equal("It goes into main, not sofa/DEMO-1.", MergeQueueRules.ProblemQueueing("sofa/DEMO-1", Read(into: "main")));
        Assert.Equal("It is no longer open.", MergeQueueRules.ProblemQueueing("sofa/DEMO-1", Read(state: "closed")));
    }
}
