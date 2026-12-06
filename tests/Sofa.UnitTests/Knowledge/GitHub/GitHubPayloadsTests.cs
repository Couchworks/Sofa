using Sofa.Knowledge.GitHub;

namespace Sofa.UnitTests.Knowledge.GitHub;

public class GitHubPayloadsTests
{
    private static string Push(string gitRef, bool deleted = false) =>
        $$$"""{"ref":"{{{gitRef}}}","before":"a","after":"b","deleted":{{{(deleted ? "true" : "false")}}},"repository":{"full_name":"acme/web","default_branch":"main"}}""";

    [Fact]
    public void A_push_to_the_default_branch_names_its_Repository()
    {
        Assert.Equal("acme/web", GitHubPayloads.MainBranchPushedIn(Push("refs/heads/main")));
    }

    [Theory]
    [InlineData("refs/heads/sofa/WEB-1", false)]
    [InlineData("refs/tags/v1", false)]
    [InlineData("refs/heads/main", true)]
    public void A_push_elsewhere_or_deleting_the_branch_names_none(string gitRef, bool deleted)
    {
        Assert.Null(GitHubPayloads.MainBranchPushedIn(Push(gitRef, deleted)));
    }
}
