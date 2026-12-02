namespace Sofa.ArchitectureTests;

public class CallsBetweenHandlersAndEndpointsTests
{
    [Fact]
    public void handlers_and_endpoints_never_use_one_another()
    {
        Assert.Empty(CallsBetweenHandlersAndEndpoints.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_handler_calling_an_endpoint_is_the_only_one_reported()
    {
        Assert.Equal(
            ["Sofa.Flow.Labels.LabelImportHandler uses Sofa.Flow.Labels.LabelEndpoints"],
            CallsBetweenHandlersAndEndpoints.In(Codebase.Planted));
    }
}
