namespace Sofa.ArchitectureTests;

public class ImpureDecisionsTests
{
    [Fact]
    public void rules_and_entities_depend_on_no_db_bus_http_logger_or_clock_and_wait_on_nothing()
    {
        Assert.Empty(ImpureDecisions.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_rules_taking_a_time_provider_and_entity_with_an_async_method_are_the_only_ones_reported()
    {
        Assert.Equal(
        [
            "Sofa.Flow.Labels.Label has async ArchiveAsync",
            "Sofa.Flow.Labels.LabelRules uses System.TimeProvider",
        ], ImpureDecisions.In(Codebase.Planted));
    }
}
