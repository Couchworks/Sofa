using Sofa.Contracts;
using Sofa.Contracts.Connections;
using Yarp.ReverseProxy.Configuration;

namespace Sofa.AppGateway.Proxy;

public static class ProxiedRoutes
{
    private const int BeforeTheWebClientsCatchAll = 100;

    private static readonly IReadOnlyList<string> IdentitysOwnPaths = ["/connect/{**rest}", "/.well-known/{**rest}", "/account/{**rest}"];

    public static IReadOnlyList<RouteConfig> Routes { get; } =
    [
        .. IdentitysOwnPaths.Select((path, index) => To(SofaServices.Identity, $"identity-{index}", path)),
        To(SofaServices.Connections, "github-webhooks", GitHubAppPaths.Webhooks, HttpMethods.Post),
    ];

    public static IReadOnlyList<ClusterConfig> Clusters { get; } = [Of(SofaServices.Identity), Of(SofaServices.Connections)];

    private static RouteConfig To(string service, string routeId, string path, params string[] methods) => new()
    {
        RouteId = routeId,
        ClusterId = service,
        Order = BeforeTheWebClientsCatchAll,
        Match = new RouteMatch { Path = path, Methods = methods.Length == 0 ? null : methods },
    };

    private static ClusterConfig Of(string service) => new()
    {
        ClusterId = service,
        Destinations = new Dictionary<string, DestinationConfig>
        {
            [service] = new() { Address = $"http://{service}" },
        },
    };
}
