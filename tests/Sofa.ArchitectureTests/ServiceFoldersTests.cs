namespace Sofa.ArchitectureTests;

public class ServiceFoldersTests
{
    [Fact]
    public void only_program_sits_at_a_services_root_and_every_namespace_is_its_folders()
    {
        Assert.Empty(ServiceFolders.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_root_file_and_namespace_off_its_folder_are_the_only_ones_reported()
    {
        Assert.Equal(
        [
            "Flow/FlowSetup.cs sits at the service's root",
            "Flow/Labels/LabelColours.cs declares namespace Sofa.Flow.Colours, not Sofa.Flow.Labels",
        ], ServiceFolders.In(Codebase.Planted));
    }
}
