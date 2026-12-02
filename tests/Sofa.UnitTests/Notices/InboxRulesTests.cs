using Sofa.Contracts.Flow;
using Sofa.Notices.Inbox;

namespace Sofa.UnitTests.Notices;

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
        Assert.All(Enum.GetValues<WaitKind>(), kind => InboxHandler.KindOf(kind));
        Assert.Equal(InboxItemKind.MergeRefused, InboxHandler.KindOf(WaitKind.MergeRefused));
    }
}
