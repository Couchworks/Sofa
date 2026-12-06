using Sofa.Code.GitHub;
using Sofa.Code.MergeQueue;
using Sofa.Contracts.Code;

namespace Sofa.UnitTests.Code.MergeQueue;

public class MergeQueueRulesTests
{
    private const string Head = "4444444444444444444444444444444444444444";
    private const string MovedHead = "5555555555555555555555555555555555555555";
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    public static QueuedMerge Queued(
        string into, DateTimeOffset? queuedAt = null, DateTimeOffset? mergingSince = null, long number = 7, string? mainBranchAt = null) => new()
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
        MainBranchAt = mainBranchAt,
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

    private static PullRequestChanged Changed(bool open = true, bool merged = false, string? head = Head, string? mergeCommit = null) =>
        new("synchronize", "acme/demo", 7, "DEMO-7: A child", "https://github.com/acme/demo/pull/7", "sofa/DEMO-7", "sofa/DEMO-1", "main",
            open, merged, Now, head, mergeCommit);

    [Fact]
    public void A_root_is_queued_only_at_the_head_it_was_judged_at()
    {
        Assert.Null(MergeQueueRules.HeadMovedBeforeQueueing(Head, Read(into: "main")));
        Assert.Null(MergeQueueRules.HeadMovedBeforeQueueing(null, Read(head: MovedHead, into: "main")));
        Assert.Equal("Its head moved from 4444444 to 5555555 before it was queued to merge.",
            MergeQueueRules.HeadMovedBeforeQueueing(Head, Read(head: MovedHead, into: "main")));
    }

    [Fact]
    public void A_queued_merge_is_concluded_by_a_change_that_merges_closes_or_moves_its_pull_request()
    {
        var queued = Queued("sofa/DEMO-1");

        Assert.Equal(new MergeConcluded(MergeOutcome.Merged, "", "6666"),
            MergeQueueRules.WhatAChangeConcludes(queued, Changed(open: false, merged: true, mergeCommit: "6666")));
        Assert.Equal(new MergeConcluded(MergeOutcome.NotMerged, "It was closed.", null),
            MergeQueueRules.WhatAChangeConcludes(queued, Changed(open: false)));
        Assert.Equal(new MergeConcluded(MergeOutcome.HeadMoved, "Its head moved from 4444444 to 5555555 since it was queued to merge.", null, new string('5', 40)),
            MergeQueueRules.WhatAChangeConcludes(queued, Changed(head: MovedHead)));
        Assert.Null(MergeQueueRules.WhatAChangeConcludes(queued, Changed()));
        Assert.Null(MergeQueueRules.WhatAChangeConcludes(queued, Changed(head: null)));
    }

    [Fact]
    public void Flow_hears_of_a_merge_refused_but_not_of_one_merged_or_still_merging()
    {
        Assert.Null(MergeQueueRules.RefusalOf(MergeOutcome.Merged));
        Assert.Null(MergeQueueRules.RefusalOf(MergeOutcome.StillMerging));
        Assert.Equal(MergeRefusal.HeadMoved, MergeQueueRules.RefusalOf(MergeOutcome.HeadMoved));
        Assert.Equal(MergeRefusal.Conflicting, MergeQueueRules.RefusalOf(MergeOutcome.Conflicting));
        Assert.Equal(MergeRefusal.NotMerged, MergeQueueRules.RefusalOf(MergeOutcome.NotMerged));
    }

    [Fact]
    public void A_Publish_merges_only_while_the_main_branch_is_at_the_head_its_files_were_written_from()
    {
        var publish = Queued("main", mainBranchAt: Head);

        Assert.Null(MergeQueueRules.MainBranchMovedSince(publish, Head));
        Assert.Equal("The main branch moved from 4444444 to 5555555 since the Publish was written, so it is written again.",
            MergeQueueRules.MainBranchMovedSince(publish, MovedHead));
        Assert.Equal("The main branch moved from 4444444 to none since the Publish was written, so it is written again.",
            MergeQueueRules.MainBranchMovedSince(publish, null));
        Assert.Null(MergeQueueRules.MainBranchMovedSince(Queued("main"), MovedHead));
    }

    [Fact]
    public void A_merge_GitHub_refuses_is_explained_by_GitHubs_message_or_else_its_whole_answer()
    {
        Assert.Equal("GitHub answered 405 to merging it: At least 1 approving review is required by reviewers with write access.",
            MergeQueueRules.WhyGitHubRefused(405,
                """{"message":"At least 1 approving review is required by reviewers with write access.","documentation_url":"https://docs.github.com/rest","status":"405"}"""));
        Assert.Equal("GitHub answered 502 to merging it: Bad gateway", MergeQueueRules.WhyGitHubRefused(502, "Bad gateway"));
        Assert.Equal("GitHub answered 422 to merging it: []", MergeQueueRules.WhyGitHubRefused(422, "[]"));
    }
}
