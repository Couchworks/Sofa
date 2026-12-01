namespace Sofa.ArchitectureTests;

public class HttpWritesBetweenServicesTests
{
    [Fact]
    public void every_write_over_http_between_services_is_listed_with_its_adr()
    {
        Assert.Empty(HttpWritesBetweenServices.UnlistedIn(Codebase.Sofa));
    }

    [Fact]
    public void every_listed_write_is_still_mapped()
    {
        Assert.Empty(HttpWritesBetweenServices.ListedButUnmappedIn(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_unlisted_write_is_the_only_one_reported()
    {
        Assert.Equal(
            ["Sofa.Flow.Labels.LabelEndpoints maps POST /workspaces/{workspaceId:guid}/labels"],
            HttpWritesBetweenServices.UnlistedIn(Codebase.Planted));
    }
}
