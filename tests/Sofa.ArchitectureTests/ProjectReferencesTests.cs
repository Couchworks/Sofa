namespace Sofa.ArchitectureTests;

public class ProjectReferencesTests
{
    [Fact]
    public void a_project_under_src_references_only_contracts_service_defaults_and_shared_libraries()
    {
        Assert.Empty(ProjectReferences.BrokenIn(Repository.Services));
    }

    [Fact]
    public void the_planted_reference_from_flow_to_code_is_the_only_one_reported()
    {
        Assert.Equal(["Sofa.Flow references Sofa.Code"], ProjectReferences.BrokenIn(Repository.PlantedProjects));
    }
}
