using Sofa.Contracts.Execution;
using Sofa.Execution.Diagnostics;

namespace Sofa.UnitTests.Execution.Diagnostics;

public class PingHandlerTests
{
    [Fact]
    public void Answers_a_ping_for_the_same_round_trip_to_its_sender()
    {
        var ping = new Ping(Guid.NewGuid());

        var reply = PingHandler.Handle(ping);

        Assert.Equal(new PingAnswer(ping.RoundTripId), reply.Message);
    }
}
