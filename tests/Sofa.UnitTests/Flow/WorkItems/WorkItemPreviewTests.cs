using Sofa.Contracts.Flow;

namespace Sofa.UnitTests.Flow.WorkItems;

public class WorkItemPreviewTests : TestWorkItems
{
    private static readonly WorkItemPreview Ready = new(PreviewState.Ready, new string('1', 40), "https://abc.web.pages.dev", null, null);
    private static readonly WorkItemPreview Failed = new(PreviewState.Failed, new string('2', 40), null, "Build failed", "https://dash.cloudflare.com/log");

    [Fact]
    public void A_root_keeps_the_Preview_it_last_heard_of_and_shows_its_address_only_while_it_is_ready()
    {
        var root = Opened(Ada);

        Assert.True(root.HearPreview(Ready));
        Assert.Equal((Ready, "https://abc.web.pages.dev"), (root.Preview, root.PreviewAddress));
        Assert.False(root.HearPreview(Ready));
        Assert.True(root.HearPreview(Failed));
        Assert.Equal((Failed, (string?)null), (root.Preview, root.PreviewAddress));
    }

    [Fact]
    public void A_child_has_no_Preview_of_its_own_as_only_its_roots_Integration_branch_has_one()
    {
        var child = Split(WithAnIntegrate, SettingsPage, ThemeSwitch).Children[0];

        Assert.False(child.HearPreview(Ready));
        Assert.Null(child.Preview);
    }
}
