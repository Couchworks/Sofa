using Sofa.Contracts.Execution;
using Wolverine;

namespace Sofa.Execution.Diagnostics;

public static class PingHandler
{
    public static RespondToSender Handle(Ping ping) => Respond.ToSender(new PingAnswer(ping.RoundTripId));
}
