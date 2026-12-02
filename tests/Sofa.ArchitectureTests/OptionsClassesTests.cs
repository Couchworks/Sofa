namespace Sofa.ArchitectureTests;

public class OptionsClassesTests
{
    [Fact]
    public void every_options_class_has_a_file_of_its_own_and_a_section()
    {
        Assert.Empty(OptionsClasses.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_options_beside_another_type_and_options_without_a_section_are_the_only_ones_reported()
    {
        Assert.Equal(
        [
            "Flow/Labels/LabelImport.cs holds LabelImportOptions, which wants a file of its own",
            "Sofa.Flow.Labels.LabelColourOptions has no Section to be bound from",
        ], OptionsClasses.In(Codebase.Planted));
    }
}
