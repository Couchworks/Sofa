using Sofa.Code.PullRequests;
using Sofa.Contracts.Flow;

namespace Sofa.UnitTests.Code.PullRequests;

public class ClosingKeywordsTests
{
    private static readonly RequestRef Issue = new("acme/web", 21, "https://github.com/acme/web/issues/21");

    [Theory]
    [InlineData("Adds the button.\n\nCloses #21")]
    [InlineData("fixes acme/web#21")]
    [InlineData("Resolved: https://github.com/acme/web/issues/21")]
    [InlineData("CLOSES ACME/WEB#21 at last")]
    public void A_body_naming_the_issue_with_a_closing_keyword_is_left_as_it_is(string body)
    {
        Assert.Null(ClosingKeywords.BodyClosing(body, "acme/web", Issue));
    }

    [Theory]
    [InlineData("Adds the button.", "Adds the button.\n\nCloses #21")]
    [InlineData("Refers to #21 without closing it.", "Refers to #21 without closing it.\n\nCloses #21")]
    [InlineData("Closes #210", "Closes #210\n\nCloses #21")]
    [InlineData("", "Closes #21")]
    [InlineData(null, "Closes #21")]
    public void A_body_not_closing_the_issue_gets_a_closing_keyword_after_what_it_says(string? body, string closing)
    {
        Assert.Equal(closing, ClosingKeywords.BodyClosing(body, "acme/web", Issue));
    }

    [Fact]
    public void An_issue_in_another_Repository_is_named_with_its_Repository()
    {
        Assert.Equal("Builds it.\nCloses #21\n\nCloses acme/web#21", ClosingKeywords.BodyClosing("Builds it.\nCloses #21", "acme/api", Issue));
        Assert.Null(ClosingKeywords.BodyClosing("Closes acme/web#21", "acme/api", Issue));
    }

    [Theory]
    [InlineData("Adds the button.\n\nCloses #21", "Adds the button.")]
    [InlineData("Fixes #21 and the header.", "and the header.")]
    [InlineData("Resolves https://github.com/acme/web/issues/21\nCloses #210", "Closes #210")]
    [InlineData("Closes #21", "")]
    public void A_body_keeping_the_issue_open_loses_every_closing_keyword_naming_it(string body, string keptOpen)
    {
        Assert.Equal(keptOpen, ClosingKeywords.BodyKeepingOpen(body, "acme/web", Issue));
    }

    [Theory]
    [InlineData("Adds the button.")]
    [InlineData("Closes #210")]
    [InlineData(null)]
    public void A_body_not_closing_the_issue_is_left_as_it_is_to_keep_it_open(string? body)
    {
        Assert.Null(ClosingKeywords.BodyKeepingOpen(body, "acme/web", Issue));
    }
}
