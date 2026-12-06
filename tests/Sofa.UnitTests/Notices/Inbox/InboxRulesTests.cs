using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;
using Sofa.Contracts.Knowledge;
using Sofa.Contracts.Notices;
using Sofa.Notices.Inbox;

namespace Sofa.UnitTests.Notices.Inbox;

public class InboxRulesTests
{
    [Fact]
    public void A_Work_Item_waiting_for_its_User_shows_by_its_key_and_a_childs_by_its_roots_too()
    {
        Assert.Equal("WEB-13: Add a settings page", InboxRules.TitleOf("WEB-13", null, "Add a settings page"));
        Assert.Equal("WEB-15 of WEB-13: Theme switch", InboxRules.TitleOf("WEB-15", "WEB-13", "Theme switch"));
    }

    [Fact]
    public void A_wait_heard_settled_before_it_was_heard_awaited_files_nothing_in_the_Inbox()
    {
        var waitId = Guid.NewGuid();
        var workspaceId = Guid.NewGuid();

        Assert.True(InboxRules.StillAwaited(null));
        Assert.True(InboxRules.StillAwaited(new HeardWait { WaitId = waitId, WorkspaceId = workspaceId }));
        Assert.False(InboxRules.StillAwaited(new HeardWait { WaitId = waitId, WorkspaceId = workspaceId, SettledAt = DateTimeOffset.UnixEpoch }));
    }

    [Fact]
    public void Every_wait_of_a_Work_Item_has_its_kind_in_the_Inbox_a_child_Sofa_could_not_merge_among_them()
    {
        Assert.All(Enum.GetValues<WaitKind>(), kind => InboxRules.KindOf(kind));
        Assert.Equal(InboxItemKind.MergeRefused, InboxRules.KindOf(WaitKind.MergeRefused));
    }

    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private static WorkItemAwaitsUser Awaits(string why = "Approve the spec.", string? rootKey = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "WEB", Guid.NewGuid(), "WEB-15", "Theme switch", Guid.NewGuid(),
            WaitKind.Approval, why, "https://sofa.example.com/projects/WEB/work-items/WEB-15", Now, rootKey);

    [Fact]
    public void A_Work_Item_awaiting_its_User_is_filed_for_that_User_with_its_wait_as_the_subject()
    {
        var awaits = Awaits(rootKey: "WEB-13");
        var item = InboxRules.ItemFor(awaits);

        Assert.Equal((InboxItemKind.Approval, InboxAudience.TheUser, awaits.UserId, awaits.WaitId, "WEB-15 of WEB-13: Theme switch", Now),
            (item.Kind, item.For, item.UserId, item.SubjectId, item.Title, item.RaisedAt));
        Assert.Equal(new InboxChanged(awaits.WorkspaceId, awaits.UserId), InboxRules.ChangeOf(item));
    }

    [Fact]
    public void Validate_is_filed_for_every_User_of_the_Project_titled_by_what_to_do_and_its_merge_for_the_User_who_delegated_it()
    {
        var validate = InboxRules.ItemFor(Awaits() with { Kind = WaitKind.Validation });
        var merging = InboxRules.ItemFor(Awaits() with { Kind = WaitKind.AcceptedToMerge });

        Assert.Equal((InboxItemKind.Validation, InboxAudience.TheProjectsUsers, (Guid?)null, "Validate WEB-15: Theme switch"),
            (validate.Kind, validate.For, validate.UserId, validate.Title));
        Assert.Equal(new InboxChanged(validate.WorkspaceId, null), InboxRules.ChangeOf(validate));
        Assert.Equal((InboxItemKind.AcceptedToMerge, InboxAudience.TheUser), (merging.Kind, merging.For));
    }

    [Fact]
    public void A_wait_too_long_to_tell_is_cut_at_the_Inboxs_longest_detail()
    {
        var detail = InboxRules.DetailOf(new string('x', InboxRules.LongestDetail + 10));

        Assert.Equal(InboxRules.LongestDetail, detail.Length);
        Assert.EndsWith("…", detail);
        Assert.Equal("Short.", InboxRules.DetailOf("Short."));
    }

    [Fact]
    public void A_Request_awaiting_delegation_is_filed_for_the_Workspaces_Admins()
    {
        var awaiting = new RequestAwaitingDelegation(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "WEB", "Add a footer",
            new RequestRef("acme/web", 12, "https://github.com/acme/web/issues/12"), "grace", Now);
        var item = InboxRules.ItemFor(awaiting, Now);

        Assert.Equal((InboxItemKind.RequestAwaitingDelegation, InboxAudience.TheWorkspacesAdmins, null, awaiting.RequestId),
            (item.Kind, item.For, item.UserId, item.SubjectId));
        Assert.StartsWith("acme/web#12 was labelled by grace", item.Detail);
        Assert.Equal(new InboxChanged(awaiting.WorkspaceId, null), InboxRules.ChangeOf(item));
    }

    [Fact]
    public void A_wait_settled_keeps_when_it_was_first_settled_and_is_heard_even_before_it_was_awaited()
    {
        var (waitId, workspaceId) = (Guid.NewGuid(), Guid.NewGuid());
        var heard = new HeardWait { WaitId = waitId, WorkspaceId = workspaceId, SettledAt = Now.AddMinutes(-5) };

        var settledAgain = InboxRules.Settled(heard, waitId, workspaceId, Now);
        var settledFirst = InboxRules.Settled(null, waitId, workspaceId, Now);

        Assert.Equal(Now.AddMinutes(-5), settledAgain.SettledAt);
        Assert.Equal((waitId, Now), (settledFirst.WaitId, settledFirst.SettledAt));
    }

    [Fact]
    public void A_proposal_awaiting_a_User_is_filed_for_every_User_of_the_Project_as_a_proposal_from_its_Work_Item()
    {
        var awaits = new ProposalAwaitsUser(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "WEB", "WEB-15", "Term: Saved filter", Now);

        var item = InboxRules.ItemFor(awaits);

        Assert.Equal((InboxItemKind.Proposal, InboxAudience.TheProjectsUsers, (Guid?)null, awaits.ProposalId, "Proposal from WEB-15", "Term: Saved filter"),
            (item.Kind, item.For, item.UserId, item.SubjectId, item.Title, item.Detail));
        Assert.Equal(("WEB", "WEB-15", "/work-items/WEB-15", Now), (item.ProjectKey, item.WorkItemKey, item.Url, item.RaisedAt));
        Assert.Equal(new InboxChanged(awaits.WorkspaceId, null), InboxRules.ChangeOf(item));
    }

    [Fact]
    public void A_Publish_whose_merge_GitHub_refused_waits_for_the_Workspaces_Admins_with_its_pull_request()
    {
        var awaits = new PublishAwaitsAdmin(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "WEB", "WEB-15", "Publish WEB-15's decision: Saved filters",
            "GitHub answered 405 to merging it: a review is required.", "https://github.com/acme/web/pull/41", Now);

        var item = InboxRules.ItemFor(awaits);

        Assert.Equal((InboxItemKind.PublishRefused, InboxAudience.TheWorkspacesAdmins, (Guid?)null, awaits.PublishId, "Not Published: Publish WEB-15's decision: Saved filters"),
            (item.Kind, item.For, item.UserId, item.SubjectId, item.Title));
        Assert.Equal("Sofa couldn't merge it: GitHub answered 405 to merging it: a review is required. Merge its pull request on GitHub to Publish it.", item.Detail);
        Assert.Equal(("WEB", "WEB-15", "https://github.com/acme/web/pull/41", Now), (item.ProjectKey, item.WorkItemKey, item.Url, item.RaisedAt));
        Assert.Equal(new InboxChanged(awaits.WorkspaceId, null), InboxRules.ChangeOf(item));
    }
}
