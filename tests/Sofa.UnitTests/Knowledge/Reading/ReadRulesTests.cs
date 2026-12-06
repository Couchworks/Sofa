using Sofa.Knowledge.Bindings;
using Sofa.Knowledge.Reading;

namespace Sofa.UnitTests.Knowledge.Reading;

public class ReadRulesTests
{
    private static readonly Guid Project = Guid.NewGuid();

    private static KeptBinding Binding(long pushesSeen = 0, string repository = "acme/web", string folder = "docs/adr/", string glossary = "CONTEXT.md") =>
        new()
        {
            ProjectId = Project, WorkspaceId = Guid.NewGuid(), ProjectKey = "WEB", ConnectionId = Guid.NewGuid(), Keeps = true,
            Repository = repository, DecisionsFolder = folder, GlossaryFile = glossary, PushesSeen = pushesSeen,
        };

    private static HeadRead ReadAt(long push) => new()
    {
        ProjectId = Project, Repository = "acme/web", DecisionsFolder = "docs/adr/", GlossaryFile = "CONTEXT.md",
        Commit = new string('a', 40), ReadAtPush = push,
    };

    [Fact]
    public void Nothing_read_yet_is_to_be_read()
    {
        Assert.False(ReadRules.IsCurrent(null, Binding()));
    }

    [Fact]
    public void What_was_read_since_the_last_push_to_the_main_branch_is_current()
    {
        Assert.True(ReadRules.IsCurrent(ReadAt(push: 3), Binding(pushesSeen: 3)));
    }

    [Fact]
    public void A_push_to_the_main_branch_since_it_was_read_makes_it_to_be_read_again()
    {
        Assert.False(ReadRules.IsCurrent(ReadAt(push: 3), Binding(pushesSeen: 4)));
    }

    [Theory]
    [InlineData("acme/docs", "docs/adr/", "CONTEXT.md")]
    [InlineData("acme/web", "decisions/", "CONTEXT.md")]
    [InlineData("acme/web", "docs/adr/", "GLOSSARY.md")]
    public void What_was_read_for_another_binding_is_to_be_read_again(string repository, string folder, string glossary)
    {
        Assert.False(ReadRules.IsCurrent(ReadAt(push: 0), Binding(repository: repository, folder: folder, glossary: glossary)));
    }
}
