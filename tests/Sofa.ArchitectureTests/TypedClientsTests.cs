namespace Sofa.ArchitectureTests;

public class TypedClientsTests
{
    [Fact]
    public void every_typed_client_is_named_for_the_service_it_calls_once_in_its_service()
    {
        Assert.Empty(TypedClients.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_client_named_for_no_service_and_two_clients_of_one_name_are_the_only_ones_reported()
    {
        Assert.Equal(
        [
            "Sofa.Flow.Labels.LabelsClient is a typed client named for no other service",
            "Flow has 2 typed clients named CodeBranches",
        ], TypedClients.In(Codebase.Planted));
    }
}
