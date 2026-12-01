namespace Sofa.ArchitectureTests;

public class ContractFoldersTests
{
    [Fact]
    public void a_folders_commands_are_handled_and_its_events_published_by_its_service()
    {
        Assert.Empty(ContractFolders.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_command_in_another_services_folder_is_the_only_one_reported()
    {
        Assert.Equal(["Sofa.Contracts.Flow.MergeBranch is handled by Code"], ContractFolders.In(Codebase.Planted));
    }
}
