namespace Sofa.ArchitectureTests;

public class GatewaysWaitingOnNoAnswerTests
{
    [Fact]
    public void neither_gateway_waits_on_a_service_handling_a_message_it_wants_no_answer_to()
    {
        Assert.Empty(GatewaysWaitingOnNoAnswer.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_gateway_waiting_on_a_count_is_the_only_one_reported()
    {
        Assert.Equal(["Sofa.AppGateway.Labels.LabelEndpoints waits on InvokeAsync for no answer"], GatewaysWaitingOnNoAnswer.In(Codebase.Planted));
    }
}
