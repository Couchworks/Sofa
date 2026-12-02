using Sofa.Identity.GitHub;

namespace Sofa.UnitTests.Identity.GitHub;

public class GitHubSignInRulesTests
{
    private const string ReturnUrl = "/connect/authorize?client_id=sofa-web&state=abc";

    private static GitHubAuthorization Started(Guid? linkingUserId = null, string? returnUrl = null) =>
        new() { StateHash = "hash", LinkingUserId = linkingUserId, ReturnUrl = returnUrl, ExpiresAt = DateTimeOffset.UnixEpoch };

    [Fact]
    public void A_sign_in_continues_only_with_the_state_this_browser_remembers()
    {
        Assert.True(GitHubSignInRules.SameState("the-state", "the-state"));
        Assert.False(GitHubSignInRules.SameState("the-state", "another-state"));
        Assert.False(GitHubSignInRules.SameState(null, "the-state"));
        Assert.False(GitHubSignInRules.SameState("the-state", null));
    }

    [Fact]
    public void Only_a_return_to_Sofas_own_authorization_is_kept()
    {
        Assert.Equal(ReturnUrl, GitHubSignInRules.SafeReturnUrl(ReturnUrl));
        Assert.Null(GitHubSignInRules.SafeReturnUrl("https://evil.example.com/connect/authorize?x=1"));
        Assert.Null(GitHubSignInRules.SafeReturnUrl("/connect/authorize"));
        Assert.Null(GitHubSignInRules.SafeReturnUrl(null));
        Assert.Equal("/", GitHubSignInRules.AfterSigningIn("https://evil.example.com/"));
        Assert.Equal(ReturnUrl, GitHubSignInRules.AfterSigningIn(ReturnUrl));
    }

    [Fact]
    public void A_refused_sign_in_goes_back_to_the_sign_in_page_with_its_problem_and_where_it_was_going()
    {
        Assert.Equal("/sign-in?problem=GitHub%20didn%27t%20sign%20you%20in.&returnUrl=%2Fconnect%2Fauthorize%3Fclient_id%3Dsofa-web%26state%3Dabc",
            GitHubSignInRules.NoAccountFromGitHub(Started(returnUrl: ReturnUrl)));
        Assert.StartsWith("/sign-in?problem=No%20User%20has%20the%20GitHub%20account%20ada.",
            GitHubSignInRules.NoUserHas("ada", returnUrl: null));
    }

    [Fact]
    public void A_link_goes_back_home_saying_whether_it_was_done_and_why_not()
    {
        Assert.Equal("/?github-link=done", GitHubSignInRules.AfterLinking(null, "ada"));
        Assert.Equal("/?github-link=failed&problem=You%20already%20have%20another%20GitHub%20account%20linked.",
            GitHubSignInRules.AfterLinking(LinkRefusal.UserHasAnotherGitHubAccount, "ada"));
        Assert.Equal("/?github-link=failed&problem=The%20GitHub%20account%20ada%20belongs%20to%20another%20User.",
            GitHubSignInRules.AfterLinking(LinkRefusal.GitHubAccountHasAnotherUser, "ada"));
        Assert.Equal("/?github-link=failed&problem=GitHub%20didn%27t%20sign%20you%20in.",
            GitHubSignInRules.NoAccountFromGitHub(Started(linkingUserId: Guid.NewGuid())));
    }
}
