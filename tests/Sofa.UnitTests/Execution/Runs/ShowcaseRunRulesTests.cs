using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Execution.Runs;

namespace Sofa.UnitTests.Execution.Runs;

public class ShowcaseRunRulesTests
{
    private const string Preview = "https://aaaa.web.pages.dev";

    private static readonly ShowcaseCheck Dark = new("The page turns dark.", Preview, ["Open the page.", "Click the switch."], "shots/dark.png");

    private static FinishRun Showcasing(IReadOnlyList<ShowcaseCheck>? checks, params string[] attachments) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "showcased", "The theme switch, shown.", attachments, Checks: checks);

    private static string? ProblemWith(FinishRun finish, string? previewAddress = Preview) =>
        RunRules.ProblemWith(finish, PhaseName.Showcase, previewAddress: previewAddress);

    [Fact]
    public void A_Showcase_finishes_showcased_with_its_checks_each_screenshot_attached()
    {
        Assert.Null(ProblemWith(Showcasing([Dark], "/work/shots/dark.png")));
        Assert.Null(ProblemWith(Showcasing([Dark with { Screenshot = "./shots/dark.png" }], "shots/dark.png")));
    }

    [Fact]
    public void A_Showcase_without_checks_is_refused()
    {
        Assert.Equal("A Showcase lists its checks in `checks`: one per acceptance criterion, each with its steps and its screenshot.",
            ProblemWith(Showcasing(null)));
        Assert.NotNull(ProblemWith(Showcasing([])));
    }

    [Fact]
    public void A_check_without_its_screenshot_or_with_one_not_attached_is_refused()
    {
        Assert.Equal("Check 1, The page turns dark., has no screenshot: take one in the Preview, attach it and name its path in the check's `screenshot`.",
            ProblemWith(Showcasing([Dark with { Screenshot = null }])));
        Assert.Equal("Check 1's screenshot, shots/dark.png, isn't among the attachments: attach it too.",
            ProblemWith(Showcasing([Dark], "shots/light.png")));
    }

    [Fact]
    public void A_check_without_steps_or_a_criterion_is_refused()
    {
        Assert.Equal("Check 1 has no steps: say what a User does in the Preview to see it, one step each.",
            ProblemWith(Showcasing([Dark with { Steps = [] }], "shots/dark.png")));
        Assert.NotNull(ProblemWith(Showcasing([Dark with { Steps = ["Open the page.", " "] }], "shots/dark.png")));
        Assert.NotNull(ProblemWith(Showcasing([Dark with { Criterion = " " }], "shots/dark.png")));
    }

    [Fact]
    public void A_Showcase_without_a_Preview_takes_checks_without_screenshots()
    {
        Assert.Null(ProblemWith(Showcasing([Dark with { Screenshot = null, Address = null }]), previewAddress: null));
    }

    [Fact]
    public void Only_a_Showcase_lists_checks()
    {
        Assert.Equal("Only a Showcase lists checks; finish this Run without `checks`.",
            RunRules.ProblemWith(Showcasing([Dark]) with { Outcome = "specified" }, PhaseName.Spec));
    }

    [Fact]
    public void A_checks_screenshot_is_named_as_its_attachment_is_kept_by_its_file_name()
    {
        var checks = ShowcaseRules.ChecksOf(Showcasing([Dark with { Criterion = " The page turns dark. ", Steps = [" Open the page. "] }], "shots/dark.png"));

        Assert.Equivalent(new[] { new ShowcaseCheck("The page turns dark.", Preview, ["Open the page."], "dark.png") }, checks, strict: true);
    }
}
