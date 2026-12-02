using Microsoft.AspNetCore.Authentication;
using Sofa.Contracts.Identity;
using Sofa.Identity.Data;
using Sofa.Identity.SignIn;
using Sofa.Identity.Tokens;

namespace Sofa.Identity.GitHub;

public static class GitHubSignInEndpoints
{
    public const string StartPath = "/account/github/sign-in";
    public const string CallbackPath = "/account/github/callback";
    public static IEndpointRouteBuilder MapGitHubSignIn(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/account/github", async (ConnectionsGitHub connections, CancellationToken cancellation) =>
            new GitHubSignInAvailable(await connections.SignInAppAsync(cancellation) is not null));
        endpoints.MapGet(StartPath, StartSignIn);
        endpoints.MapGet(CallbackPath, Callback);
        return endpoints;
    }

    private static async Task<IResult> StartSignIn(
        string? returnUrl, GitHubAuthorizations authorizations, HttpContext http, CancellationToken cancellation)
    {
        var safeReturnUrl = GitHubSignInRules.SafeReturnUrl(returnUrl);
        var started = await authorizations.StartAsync(linkingUserId: null, safeReturnUrl, cancellation);
        if (started is null)
        {
            return Results.Redirect(GitHubSignInRules.SignInRefused(GitHubSignInRules.NoGitHubAppYet, safeReturnUrl));
        }

        RememberState(http, started.State);
        return Results.Redirect(started.AuthorizeUrl);
    }

    private static async Task<IResult> Callback(
        string? code,
        string? state,
        string? error,
        HttpContext http,
        GitHubAuthorizations authorizations,
        ConnectionsGitHub connections,
        GitHubAccountLinks links,
        ILogger<GitHubAuthorization> logger,
        CancellationToken cancellation)
    {
        var remembered = http.Request.Cookies[GitHubSignInState.Cookie];
        http.Response.Cookies.Delete(GitHubSignInState.Cookie, new CookieOptions { Path = GitHubSignInState.CookiePath });
        var started = GitHubSignInRules.SameState(remembered, state)
            ? await authorizations.TakeOnceAsync(state!, cancellation)
            : null;
        if (started is null)
        {
            return Results.Redirect(GitHubSignInRules.SignInRefused(GitHubSignInRules.DidNotStartHere, returnUrl: null));
        }

        var account = error is null && code is not null ? await connections.AccountOfAsync(code, cancellation) : null;
        if (account is null)
        {
            return Results.Redirect(GitHubSignInRules.NoAccountFromGitHub(started));
        }

        if (started.LinkingUserId is { } userId)
        {
            var refusal = await links.LinkAsync(userId, account, cancellation);
            logger.LogInformation("Linking GitHub account {GitHubLogin} to User {UserId}: {Outcome}",
                account.Login, userId, refusal?.ToString() ?? "linked");
            return Results.Redirect(GitHubSignInRules.AfterLinking(refusal, account.Login));
        }

        var user = await links.SignInAsAsync(account, cancellation);
        if (user is null)
        {
            logger.LogInformation("Refused signing in GitHub account {GitHubLogin}, which no User has", account.Login);
            return Results.Redirect(GitHubSignInRules.NoUserHas(account.Login, started.ReturnUrl));
        }

        await http.SignInAsync(SignInCookie.Scheme, SignInCookie.For(user));
        return Results.Redirect(GitHubSignInRules.AfterSigningIn(started.ReturnUrl));
    }

    private static void RememberState(HttpContext http, string state) =>
        http.Response.Cookies.Append(GitHubSignInState.Cookie, state, new CookieOptions
        {
            Path = GitHubSignInState.CookiePath,
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = http.Request.IsHttps,
            MaxAge = GitHubSignInState.Lifetime,
        });
}

public sealed record GitHubSignInAvailable(bool Available);
