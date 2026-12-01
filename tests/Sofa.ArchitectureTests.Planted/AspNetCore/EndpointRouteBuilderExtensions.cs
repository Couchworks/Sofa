using Microsoft.AspNetCore.Routing;

namespace Microsoft.AspNetCore.Builder;

public static class EndpointRouteBuilderExtensions
{
    public static RouteGroupBuilder MapGroup(this IEndpointRouteBuilder endpoints, string prefix) => new();

    public static IEndpointRouteBuilder MapGet(this IEndpointRouteBuilder endpoints, string pattern, Delegate handler) => endpoints;

    public static IEndpointRouteBuilder MapPost(this IEndpointRouteBuilder endpoints, string pattern, Delegate handler) => endpoints;

    public static IEndpointRouteBuilder MapPut(this IEndpointRouteBuilder endpoints, string pattern, Delegate handler) => endpoints;

    public static IEndpointRouteBuilder MapMethods(
        this IEndpointRouteBuilder endpoints, string pattern, IEnumerable<string> methods, Delegate handler) => endpoints;
}
