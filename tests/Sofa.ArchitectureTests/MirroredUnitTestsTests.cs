namespace Sofa.ArchitectureTests;

public class MirroredUnitTestsTests
{
    [Fact]
    public void every_unit_test_sits_in_the_folder_of_the_source_it_tests()
    {
        Assert.Empty(MirroredUnitTests.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_test_of_no_source_folder_and_test_off_its_folder_are_the_only_ones_reported()
    {
        Assert.Equal(
        [
            "UnitTests/Code/Pushes/PushRulesTests.cs mirrors no source folder Code/Pushes",
            "UnitTests/Flow/Labels/LabelArchiveTests.cs declares namespace Sofa.UnitTests.Flow, not Sofa.UnitTests.Flow.Labels",
        ], MirroredUnitTests.In(Codebase.Planted));
    }
}
