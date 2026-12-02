namespace Sofa.ArchitectureTests;

public class FakesOfTheirOwnTests
{
    [Fact]
    public void unit_tests_answer_http_and_tell_the_time_only_through_the_shared_fakes()
    {
        Assert.Empty(FakesOfTheirOwn.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_handler_and_clock_of_a_tests_own_are_the_only_ones_reported()
    {
        Assert.Equal(
        [
            "Sofa.UnitTests.Flow.Labels.LabelRulesTests defines its own TimeProvider",
            "Sofa.UnitTests.Flow.Labels.LabelsClientTests defines its own HttpMessageHandler",
        ], FakesOfTheirOwn.In(Codebase.Planted));
    }
}
