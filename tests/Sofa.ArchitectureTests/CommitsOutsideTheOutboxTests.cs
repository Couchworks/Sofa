namespace Sofa.ArchitectureTests;

public class CommitsOutsideTheOutboxTests
{
    [Fact]
    public void handlers_and_endpoints_leave_saving_and_sending_to_the_outbox()
    {
        Assert.Empty(CommitsOutsideTheOutbox.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_handler_saving_itself_and_endpoint_publishing_after_saving_are_the_only_ones_reported()
    {
        Assert.Equal(
        [
            "Sofa.Flow.Labels.LabelEndpoints calls PublishAsync",
            "Sofa.Flow.Labels.LabelEndpoints calls SaveChangesAsync",
            "Sofa.Flow.Labels.LabelHandler calls SaveChangesAsync",
        ], CommitsOutsideTheOutbox.In(Codebase.Planted));
    }
}
