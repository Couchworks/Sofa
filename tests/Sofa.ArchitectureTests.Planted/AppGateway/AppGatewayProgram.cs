using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Sofa.AppGateway.Access;
using Sofa.AppGateway.Labels;
using Sofa.AppGateway.Projects;

namespace Sofa.AppGateway;

public static class AppGatewayProgram
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapAdminsOnly().MapProjects();
        app.MapGroup("/api/workspaces/{workspaceId:guid}").MapLabels();
        app.MapProjectNames();
    }
}
