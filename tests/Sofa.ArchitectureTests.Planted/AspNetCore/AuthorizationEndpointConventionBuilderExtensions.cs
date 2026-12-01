using Microsoft.AspNetCore.Routing;

namespace Microsoft.AspNetCore.Builder;

public static class AuthorizationEndpointConventionBuilderExtensions
{
    public static IEndpointRouteBuilder RequireAuthorization(this IEndpointRouteBuilder endpoint) => endpoint;

    public static IEndpointRouteBuilder AllowAnonymous(this IEndpointRouteBuilder endpoint) => endpoint;
}
