namespace Sofa.Contracts.Identity;

public static class GitHubSignInState
{
    public const string Cookie = "sofa_github_state";
    public const string CookiePath = "/account/github";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);
}
