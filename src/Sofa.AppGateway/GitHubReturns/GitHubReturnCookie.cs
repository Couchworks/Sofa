using System.Security.Cryptography;
using System.Text;
using Sofa.Contracts.Connections;

namespace Sofa.AppGateway.GitHubReturns;

public static class GitHubReturnCookie
{
    public const string Name = "sofa_github_return";
    public const string Path = "/github-app";

    public static void Remember(HttpContext http, GitHubReturn started, TimeSpan lifetime) =>
        http.Response.Cookies.Append(Name, started.Nonce.ToString("N"), new CookieOptions
        {
            Path = Path,
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = http.Request.IsHttps,
            MaxAge = lifetime,
        });

    public static bool CameFromTheSameBrowser(HttpContext http, GitHubReturn started) =>
        http.Request.Cookies[Name] is { } remembered
        && CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(remembered), Encoding.ASCII.GetBytes(started.Nonce.ToString("N")));

    public static void Forget(HttpContext http) =>
        http.Response.Cookies.Delete(Name, new CookieOptions { Path = Path });
}
