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
}
