using Sofa.Code.PullRequests;

namespace Sofa.UnitTests.Code.PullRequests;

public class MergedWithItsStackTests
{
    [Fact]
    public void A_pull_request_closed_as_merged_with_its_Stack_names_the_merge_that_brought_its_work_in()
    {
        var comment = MergedWithItsStack.Comment("WEB-12", "WEB-16", "https://github.com/acme/web/pull/31");

        Assert.Equal("WEB-12 was accepted with WEB-16, above it in its Stack, and reached the main branch in the merge of WEB-16's pull request "
            + "https://github.com/acme/web/pull/31, which holds this pull request's work. Sofa closes this one, as it has nothing left to merge.", comment);
    }
}
