using Sofa.AppGateway.GitHubReturns;

namespace Sofa.AppGateway.Access;

public static class GitHubReturnAccess
{
    public const string ProblemQuery = "problem";
    public const string UpdatedOnGitHub = "updated";

    public const string ReturnSofaDidNotStart =
        "GitHub came back to Sofa with a return Sofa didn't start in this browser, one already used, or one that has expired. " +
        "Start again from Sofa.";

    public const string NoLongerAnAdmin = "Only an Admin of the Workspace may finish this, and whoever started it no longer is one.";

    private const string StateQuery = "state";
    private const string SetupActionQuery = "setup_action";
    private const string GitHubChangedAnInstallationOnItsOwn = "update";

    public static RouteGroupBuilder MapReturnsFromGitHubAnAdminStarted(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGroup("").ExcludeFromDescription();

    public static IApplicationBuilder UseReturnsFromGitHubAnAdminStarted(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            if (context.GetEndpoint()?.Metadata.GetMetadata<GitHubReturnPlace>() is not { } place)
            {
                await next(context);
                return;
            }

            if (await RefusalOfAsync(context, place) is { } refused)
            {
                await refused.ExecuteAsync(context);
                return;
            }

            await next(context);
        });

    public static IResult BackToTheWebClient(string query, string? problem) =>
        Results.Redirect(problem is null
            ? $"/?{query}=done"
            : $"/?{query}=failed&{ProblemQuery}={Uri.EscapeDataString(problem)}");

    private static async Task<IResult?> RefusalOfAsync(HttpContext http, GitHubReturnPlace place)
    {
        var state = http.Request.Query[StateQuery].SingleOrDefault();
        if (state is null && http.Request.Query[SetupActionQuery] == GitHubChangedAnInstallationOnItsOwn)
        {
            return Results.Redirect($"/?{place.Query}={UpdatedOnGitHub}");
        }

        var started = http.RequestServices.GetRequiredService<GitHubReturnStates>().Read(state, place.To);
        if (started is null || !GitHubReturnCookie.CameFromTheSameBrowser(http, started))
        {
            return BackToTheWebClient(place.Query, ReturnSofaDidNotStart);
        }

        GitHubReturnCookie.Forget(http);
        if (!await http.RequestServices.GetRequiredService<WorkspaceAdmins>().IsAdminAsync(started.AdminUserId, started.WorkspaceId, http.RequestAborted))
        {
            return BackToTheWebClient(place.Query, NoLongerAnAdmin);
        }

        http.Features.Set(new StartedGitHubReturn(started));
        return null;
    }
}
