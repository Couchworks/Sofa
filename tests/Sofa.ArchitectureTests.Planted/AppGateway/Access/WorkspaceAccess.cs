using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Sofa.AppGateway.Access;

public static class WorkspaceAccess
{
    public static RouteGroupBuilder MapAdminsOnly(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGroup("/api/workspaces/{workspaceId:guid}");
}
