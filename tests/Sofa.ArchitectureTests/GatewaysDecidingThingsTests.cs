namespace Sofa.ArchitectureTests;

public class GatewaysDecidingThingsTests
{
    [Fact]
    public void neither_gateway_keeps_data_of_its_own_or_uses_a_rules_type()
    {
        Assert.Empty(GatewaysDecidingThings.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_gateway_db_context_and_use_of_a_rules_type_are_the_only_ones_reported()
    {
        Assert.Equal(
        [
            "Sofa.AgentGateway.Data.AgentGatewayDb is a DbContext",
            "Sofa.AppGateway.Projects.ProjectEndpoints uses Sofa.AppGateway.Projects.ProjectRules",
        ], GatewaysDecidingThings.In(Codebase.Planted));
    }
}
