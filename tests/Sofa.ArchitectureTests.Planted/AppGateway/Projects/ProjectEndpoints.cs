using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Sofa.AppGateway.Projects;

public static class ProjectEndpoints
{
    public static RouteGroupBuilder MapProjects(this RouteGroupBuilder workspace)
    {
        workspace.MapPost("/projects", (string key) => ProjectRules.KeyOf(key));
        return workspace;
    }

    public static IEndpointRouteBuilder MapProjectNames(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/project-names", () => "names").RequireAuthorization();
        endpoints.MapGet("/api/project-count", () => 0).AllowAnonymous();
        return endpoints;
    }
}
