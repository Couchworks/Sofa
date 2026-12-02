namespace Sofa.ArchitectureTests;

public class TypeSuffixesTests
{
    [Fact]
    public void handlers_endpoints_rules_and_work_on_start_are_what_their_suffixes_say()
    {
        Assert.Empty(TypeSuffixes.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_handle_outside_a_handler_non_static_rules_two_maps_and_static_on_start_are_the_only_ones_reported()
    {
        Assert.Equal(
        [
            "Sofa.AppGateway.Projects.ProjectEndpoints has 2 Map methods, not one",
            "Sofa.Code.Branches.BranchRules isn't a static class",
            "Sofa.Flow.Labels.LabelArchive has a Handle method but isn't a …Handler",
            "Sofa.Flow.Labels.LabelsOnStart isn't a BackgroundService",
        ], TypeSuffixes.In(Codebase.Planted));
    }
}
