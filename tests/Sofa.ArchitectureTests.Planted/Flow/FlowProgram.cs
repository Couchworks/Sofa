using Microsoft.AspNetCore.Routing;
using Sofa.Flow.Agents;
using Sofa.Flow.Diagnostics;
using Sofa.Flow.Labels;

namespace Sofa.Flow;

public static class FlowProgram
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapLabels();
        app.MapAgentDiagnostics();
        app.MapRoundTrips();
        app.MapDiagnostics();
    }
}
