namespace Sofa.ArchitectureTests;

public class ContractsUsedByOneServiceTests
{
    [Fact]
    public void every_contract_is_used_by_two_services_or_more()
    {
        Assert.Empty(ContractsUsedByOneService.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_contract_used_by_flow_alone_is_the_only_one_reported()
    {
        Assert.Equal(["Sofa.Contracts.Flow.ProjectCard is used by Flow alone"], ContractsUsedByOneService.In(Codebase.Planted));
    }
}
