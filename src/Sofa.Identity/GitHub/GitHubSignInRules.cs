using System.Security.Cryptography;
using System.Text;
using Sofa.Identity.Tokens;

namespace Sofa.Identity.GitHub;

public static class GitHubSignInRules
{
    public const string ProblemQuery = "problem";
    public const string LinkQuery = "github-link";

    public const string DidNotStartHere =
        "That sign-in with GitHub didn't start in this browser, was already used, or took too long. Try again.";

    public const string NoGitHubAppYet = "Sofa's GitHub App hasn't been created yet, so no one can sign in with GitHub.";

    private const string GitHubSaidNo = "GitHub didn't sign you in.";

    public static bool SameState(string? remembered, string? state) =>
        remembered is not null && state is not null
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(remembered), Encoding.UTF8.GetBytes(state));

    public static string? SafeReturnUrl(string? returnUrl) =>
        returnUrl is not null && returnUrl.StartsWith(ConnectEndpoints.AuthorizationPath + "?", StringComparison.Ordinal)
            ? returnUrl
            : null;

    public static string SignInRefused(string problem, string? returnUrl) =>
        $"{ConnectEndpoints.WebClientSignInPage}?{ProblemQuery}={Uri.EscapeDataString(problem)}"
        + (returnUrl is null ? "" : $"&returnUrl={Uri.EscapeDataString(returnUrl)}");

    public static string NoAccountFromGitHub(GitHubAuthorization started) =>
        started.LinkingUserId is null ? SignInRefused(GitHubSaidNo, started.ReturnUrl) : LinkRefused(GitHubSaidNo);

    public static string AfterLinking(LinkRefusal? refusal, string login) => refusal switch
    {
        null => $"/?{LinkQuery}=done",
        LinkRefusal.UserHasAnotherGitHubAccount => LinkRefused("You already have another GitHub account linked."),
        _ => LinkRefused($"The GitHub account {login} belongs to another User."),
    };

    public static string NoUserHas(string login, string? returnUrl) =>
        SignInRefused($"No User has the GitHub account {login}. Ask an Admin of your Workspace to add you by your GitHub login.", returnUrl);

    public static string AfterSigningIn(string? returnUrl) => SafeReturnUrl(returnUrl) ?? "/";

    private static string LinkRefused(string problem) => $"/?{LinkQuery}=failed&{ProblemQuery}={Uri.EscapeDataString(problem)}";
}
