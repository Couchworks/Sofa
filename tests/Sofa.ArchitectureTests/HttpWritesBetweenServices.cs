namespace Sofa.ArchitectureTests;

public static class HttpWritesBetweenServices
{
    public static readonly IReadOnlyDictionary<string, string> Allowed = new Dictionary<string, string>
    {
        ["Code POST /runs/{runId:guid}/repository-token"] = "ADR 0044: a Run's Repository token, which no outbox may keep",
        ["Connections POST /connections/{connectionId:guid}/installation-tokens"] = "ADR 0027: an installation token, which no outbox may keep",
        ["Connections POST /webhooks/github"] = "ADR 0027: GitHub's webhooks, answered at once",
        ["Connections POST /github-app/sign-in/accounts"] = "ADR 0029: the code a GitHub sign-in trades for its account",
        ["Connections POST /workspaces/{workspaceId:guid}/api-keys"] = "ADR 0032: an API key, which no outbox may keep",
        ["Connections POST /workspaces/{workspaceId:guid}/api-keys/{apiKeyId:guid}/opened-for-a-run"] = "ADR 0032: an API key opened for a Run",
        ["Execution PUT /runners/{runnerId:guid}/sign-in"] = "ADR 0033: a Runner's sign-in told by `sofa runner login`",
        ["Identity POST /account/setup"] = "ADR 0025: the first User's setup, through the App Gateway's proxy",
        ["Identity POST /account/sign-in"] = "ADR 0025: signing in, through the App Gateway's proxy",
        ["Identity POST /connect/token"] = "ADR 0025: tokens, through the App Gateway's proxy",
        ["Identity POST /connect/endsession"] = "ADR 0025: signing out, through the App Gateway's proxy",
        ["Records PUT /workspaces/{workspaceId:guid}/runs/{runId:guid}/contribution"] = "ADR 0040: a Contribution, before its Run ends",
    };

    private static readonly HashSet<string> Gateways = ["AppGateway", "AgentGateway"];
    private static readonly HashSet<string> Writing = ["POST", "PUT", "PATCH", "DELETE"];

    public static IReadOnlyList<string> UnlistedIn(Codebase codebase) =>
    [
        .. Writes(codebase)
            .Where(route => !Allowed.ContainsKey(route.Key))
            .Select(route => $"{route.MappedBy.FullName} maps {route.Method} {route.Pattern}")
            .Distinct()
            .Order(StringComparer.Ordinal),
    ];

    public static IReadOnlyList<string> ListedButUnmappedIn(Codebase codebase) =>
        [.. Allowed.Keys.Except(Writes(codebase).Select(route => route.Key)).Order(StringComparer.Ordinal)];

    private static IEnumerable<MappedRoute> Writes(Codebase codebase) =>
        MappedRoutes.In(codebase).Where(route =>
            Writing.Contains(route.Method) && !Gateways.Contains(route.Service) && !DiagnosticsFolder.Holds(route.MappedBy));
}
