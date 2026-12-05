using Sofa.Contracts.Flow;
using Sofa.Intake.Requests;

namespace Sofa.UnitTests.Intake.Requests;

public class ValidationModeLabelsTests
{
    [Theory]
    [InlineData("sofa:gated", ValidationMode.Gated)]
    [InlineData("sofa:autonomous", ValidationMode.Autonomous)]
    [InlineData(" Sofa:Autonomous ", ValidationMode.Autonomous)]
    [InlineData("sofa", null)]
    [InlineData("sofa: validate", null)]
    public void A_label_names_a_Validation_mode_only_when_it_is_one_of_Sofas_two(string label, ValidationMode? mode)
    {
        Assert.Equal(mode, ValidationModeLabels.ModeOf(label));
    }

    [Fact]
    public void Of_an_issues_labels_the_last_naming_a_mode_wins()
    {
        Assert.Equal(ValidationMode.Gated, ValidationModeLabels.ModeAmong(["sofa:autonomous", "bug", "sofa:gated", "sofa"]));
        Assert.Null(ValidationModeLabels.ModeAmong(["sofa", "bug"]));
    }
}
