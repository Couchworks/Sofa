namespace Sofa.ArchitectureTests;

public class InterfacesOfOneImplementationTests
{
    [Fact]
    public void every_interface_in_src_has_two_implementations_across_src_and_tests()
    {
        Assert.Empty(InterfacesOfOneImplementation.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_interface_of_one_implementation_is_the_only_one_reported()
    {
        Assert.Equal(
        [
            "Sofa.Flow.Labels.ILabelPrinter has 1 implementation(s), not 2",
        ], InterfacesOfOneImplementation.In(Codebase.Planted));
    }
}
