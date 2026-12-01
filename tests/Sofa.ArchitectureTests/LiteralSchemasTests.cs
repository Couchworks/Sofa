namespace Sofa.ArchitectureTests;

public class LiteralSchemasTests
{
    [Fact]
    public void raw_sql_names_its_schema_through_the_db_context()
    {
        Assert.Empty(LiteralSchemas.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_literal_schema_is_the_only_one_reported()
    {
        Assert.Equal(["Sofa.Flow.Projects.ProjectNumbers names update flow.projects"], LiteralSchemas.In(Codebase.Planted));
    }
}
