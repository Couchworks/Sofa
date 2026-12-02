namespace Sofa.ArchitectureTests;

public class WaitsAndDatabaseReadsTests
{
    [Fact]
    public void integration_tests_wait_through_eventually_and_read_postgres_through_sofa_database()
    {
        Assert.Empty(WaitsAndDatabaseReads.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_fixed_delay_and_connection_of_a_tests_own_are_the_only_ones_reported()
    {
        Assert.Equal(
        [
            "Sofa.IntegrationTests.LabelTests reads Postgres outside Sofa.IntegrationTests.SofaDatabase",
            "Sofa.IntegrationTests.LabelTests waits a fixed Delay",
        ], WaitsAndDatabaseReads.In(Codebase.Planted));
    }
}
