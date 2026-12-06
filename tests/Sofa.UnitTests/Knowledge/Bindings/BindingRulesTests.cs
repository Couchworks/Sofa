using Sofa.Contracts.Flow;
using Sofa.Knowledge.Bindings;

namespace Sofa.UnitTests.Knowledge.Bindings;

public class BindingRulesTests
{
    private static readonly (Guid Project, Guid Workspace, Guid Connection) Ids = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static readonly Guid Project = Ids.Project;
    private static readonly Guid Workspace = Ids.Workspace;
    private static readonly Guid Connection = Ids.Connection;
    private static readonly KnowledgeBinding Defaults = new(Connection, "acme/web", "docs/adr/", "CONTEXT.md");

    private static ProjectBound Bound(long version, KnowledgeBinding? knowledge) =>
        new(Project, Workspace, "WEB", null, new CodeProviderBinding(Connection, ["acme/web"]), version, Knowledge: knowledge);

    [Fact]
    public void A_Projects_Knowledge_binding_is_copied_from_the_first_ProjectBound_heard_of()
    {
        var kept = BindingRules.Keep(null, Bound(1, Defaults));

        Assert.True(BindingRules.IsNewerThanKept(null, Bound(1, Defaults)));
        Assert.Equal((Project, Workspace, "WEB", Connection, "acme/web", "docs/adr/", "CONTEXT.md", true, 1L),
            (kept.ProjectId, kept.WorkspaceId, kept.ProjectKey, kept.ConnectionId, kept.Repository, kept.DecisionsFolder, kept.GlossaryFile,
                kept.Keeps, kept.Version));
    }

    [Fact]
    public void A_Project_bound_without_Knowledge_keeps_none()
    {
        var kept = BindingRules.Keep(BindingRules.Keep(null, Bound(1, Defaults)), Bound(2, null));

        Assert.Equal((false, 2L), (kept.Keeps, kept.Version));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void A_binding_arriving_late_or_twice_isnt_newer(long version)
    {
        var kept = BindingRules.Keep(null, Bound(2, Defaults));

        Assert.False(BindingRules.IsNewerThanKept(kept, Bound(version, null)));
    }

    [Fact]
    public void A_push_to_the_main_branch_of_the_Knowledge_Repository_through_its_Connection_concerns_the_binding()
    {
        var kept = BindingRules.Keep(null, Bound(1, Defaults));

        Assert.True(BindingRules.IsPushedBy(kept, Workspace, Connection, "ACME/web"));
        Assert.False(BindingRules.IsPushedBy(kept, Workspace, Connection, "acme/api"));
        Assert.False(BindingRules.IsPushedBy(kept, Workspace, Guid.NewGuid(), "acme/web"));
        Assert.False(BindingRules.IsPushedBy(BindingRules.Keep(kept, Bound(2, null)), Workspace, Connection, "acme/web"));
    }
}
