using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public class CorrectionFlowTests : TestWorkItems
{
    private const string RememberIt = "The switch should remember the choice after a reload.";
    private static readonly string Head = new('a', 40);
    private static readonly Guid Bo = Guid.NewGuid();
    private static readonly DateTimeOffset Later = Now.AddMinutes(10);
    private static readonly WorkItemPullRequest IntoMain = OpenPullRequest with { BaseBranch = "main" };

    private static readonly IReadOnlyList<ShowcaseCheck> TwoChecks =
    [
        new("The theme switches at once.", "https://aaaa.web.pages.dev/", ["Click the switch."], "switch.png"),
        new("The choice is kept after a reload.", "https://aaaa.web.pages.dev/", ["Click the switch.", "Reload."], "reload.png"),
    ];

    private static WorkItem Showcased(FlowOfAProject flow)
    {
        var root = InImplementOnTheSmallTrack(Opened(Ada), flow);
        root.Merge.HearPullRequest(IntoMain, Now);
        root.Showcase.HearHead(Head, flow, Now);
        Reviewed(root, flow);
        root.Showcase.HearPreview(new WorkItemPreview(PreviewState.Ready, Head, "https://aaaa.web.pages.dev", null, null), flow, Now);
        root.HearRunEnded(Finishing(root, "showcased") with { Checks = TwoChecks }, flow, Now);
        return root;
    }

    [Fact]
    public void A_Correction_of_a_root_waiting_for_its_Validation_is_filed_with_what_to_change_and_the_checks_that_failed_and_the_root_keeps_waiting()
    {
        var root = Showcased(Gated);
        var validateWait = root.WaitId;

        var correcting = root.Validate.Correct($"  {RememberIt}  ", [2], Bo);

        Assert.Null(correcting.Refusal);
        var filing = Assert.IsType<FileTheCorrection>(Assert.Single(correcting.Steps));
        Assert.Equal((RememberIt, Bo), (filing.WhatToChange, filing.ByUserId));
        Assert.Equal(["The choice is kept after a reload."], filing.FailedChecks);
        Assert.Equal((WorkItemState.AwaitsValidation, validateWait), (root.State, root.WaitId));
    }

    [Fact]
    public void A_Correction_of_a_root_merged_Unverified_ends_its_wait_for_Validation()
    {
        var root = Showcased(Autonomous);
        root.Merge.HearPullRequest(IntoMain with { State = PullRequestState.Merged }, Later);
        var validateWait = root.WaitId!.Value;

        var correcting = root.Validate.Correct(RememberIt, [], Bo);

        Assert.Equal(new FlowStep.StopAwaiting(validateWait), correcting.Steps[0]);
        Assert.IsType<FileTheCorrection>(correcting.Steps[1]);
        Assert.Null(root.Waiting);
        Assert.Equal(ValidationStanding.Unverified, root.Validation);
    }

    [Fact]
    public void A_Correction_without_what_to_change_naming_a_check_the_guide_lacks_of_a_root_short_of_Validate_or_of_a_child_is_refused()
    {
        var root = Showcased(Gated);
        var implementing = InImplementOnTheSmallTrack(Opened(Ada), Gated);
        var (_, children) = Split(Gated, SettingsPage, ThemeSwitch);

        Assert.Equal("A Correction takes what to change.", root.Validate.Correct(" ", [], Bo).Refusal);
        Assert.Equal("DEMO-1's guide has no check 3.", root.Validate.Correct(RememberIt, [3], Bo).Refusal);
        Assert.Equal("DEMO-1 has nothing to correct yet: a Correction is filed once its work waits for Validation or is done.",
            implementing.Validate.Correct(RememberIt, [], Bo).Refusal);
        Assert.Equal("WEB-14 is validated with its root.", children[0].Validate.Correct(RememberIt, [], Bo).Refusal);
    }
}
