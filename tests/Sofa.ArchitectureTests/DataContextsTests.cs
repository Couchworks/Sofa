namespace Sofa.ArchitectureTests;

public class DataContextsTests
{
    [Fact]
    public void each_service_keeps_its_one_db_context_in_data_named_after_it()
    {
        Assert.Empty(DataContexts.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_db_context_outside_data_is_the_only_one_reported()
    {
        Assert.Equal(
            ["Sofa.Code.Branches.BranchesDb is a DbContext, not Sofa.Code.Data.CodeDb"],
            DataContexts.In(Codebase.Planted));
    }
}
