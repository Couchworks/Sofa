using Sofa.Code.Bindings;
using Sofa.Code.Repositories;
using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;

namespace Sofa.UnitTests.Code.Repositories;

public class RepositoryTokenRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid WorkspaceId = Guid.NewGuid();
    private static readonly Guid ProjectId = Guid.NewGuid();

    private static RepositoryTokenAsked Asked(Sandbox sandbox, string ownBranch = "sofa/DEMO-1", params string[] alsoPushes) =>
        new(WorkspaceId, ProjectId, sandbox, ownBranch, alsoPushes);

    private static CodeBinding Binding(params string[] repositories) => new()
    {
        ProjectId = ProjectId,
        WorkspaceId = WorkspaceId,
        ProjectKey = "DEMO",
        ConnectionId = Guid.NewGuid(),
        Repositories = [.. repositories],
    };

    [Fact]
    public void A_Run_asking_for_its_own_branch_is_allowed_the_access_of_its_Sandbox()
    {
        var allowed = Assert.IsType<RepositoryTokenAsking.Allowed>(RepositoryTokenRules.Judge(Asked(Sandbox.OwnBranch)));

        Assert.Equal(RepositoryAccess.PushItsOwnBranch, allowed.Access.Access);
        Assert.Empty(allowed.AlsoPushes);
    }

    [Fact]
    public void A_Run_whose_Sandbox_has_no_token_or_whose_branch_is_not_its_own_is_refused_as_not_handed_out()
    {
        var noToken = Assert.IsType<RepositoryTokenAsking.Refused>(RepositoryTokenRules.Judge(Asked((Sandbox)99)));
        var notItsOwn = Assert.IsType<RepositoryTokenAsking.Refused>(RepositoryTokenRules.Judge(Asked(Sandbox.OwnBranch, "main")));
        var beyondItsOwn = Assert.IsType<RepositoryTokenAsking.Refused>(
            RepositoryTokenRules.Judge(Asked(Sandbox.OwnBranch, "sofa/DEMO-1", "sofa/DEMO-2")));

        Assert.All([noToken, notItsOwn, beyondItsOwn], refused => Assert.Equal(RepositoryTokenRefusal.NotHandedOut, refused.Refusal));
        Assert.Equal("Only an Integrator pushes branches beyond its own.", beyondItsOwn.Why);
    }

    [Fact]
    public void An_Integrator_pushes_each_branch_beyond_its_own_once_and_never_its_own_twice()
    {
        var allowed = Assert.IsType<RepositoryTokenAsking.Allowed>(RepositoryTokenRules.Judge(
            Asked(Sandbox.IntegrationBranch, "sofa/DEMO-1", "sofa/DEMO-2", "sofa/DEMO-1", "sofa/DEMO-2", "sofa/DEMO-3")));

        Assert.Equal(["sofa/DEMO-2", "sofa/DEMO-3"], allowed.AlsoPushes);
    }

    [Fact]
    public void An_ended_Run_or_a_Project_with_no_Repositories_gets_no_token()
    {
        var ended = new RepositoryGrant
        {
            RunId = Guid.NewGuid(), WorkspaceId = WorkspaceId, ProjectId = ProjectId, Repositories = ["acme/web"],
            Access = RepositoryAccess.Read, OwnBranch = "sofa/DEMO-1", IssuedAt = Now, ExpiresAt = Now.AddHours(1), RunEndedAt = Now,
        };

        Assert.Equal(RepositoryTokenRefusal.RunEnded, RepositoryTokenRules.RefusalIssuing(ended, Binding("acme/web"))?.Refusal);
        Assert.Equal(RepositoryTokenRefusal.NoRepositories, RepositoryTokenRules.RefusalIssuing(null, null)?.Refusal);
        Assert.Equal(RepositoryTokenRefusal.NoRepositories, RepositoryTokenRules.RefusalIssuing(null, Binding())?.Refusal);
        Assert.Null(RepositoryTokenRules.RefusalIssuing(null, Binding("acme/web")));
    }

    [Fact]
    public void A_Runs_first_token_grants_what_it_asked_and_a_fresh_one_only_moves_its_expiry()
    {
        var runId = Guid.NewGuid();
        var asked = Asked(Sandbox.IntegrationBranch, "sofa/DEMO-1", "sofa/DEMO-2");
        var allowed = (RepositoryTokenAsking.Allowed)RepositoryTokenRules.Judge(asked);

        var first = RepositoryTokenRules.Grant(runId, asked, allowed, null, Binding("acme/web"), Now, Now.AddHours(1));
        var later = RepositoryTokenRules.Grant(runId, Asked(Sandbox.IntegrationBranch, "sofa/DEMO-1", "sofa/DEMO-9"),
            allowed, first, Binding("acme/web", "acme/api"), Now.AddMinutes(50), Now.AddHours(2));

        Assert.Same(first, later);
        Assert.Equal(["acme/web"], later.Repositories);
        Assert.Equal(["sofa/DEMO-2"], later.AlsoPushes);
        Assert.Equal((Now, Now.AddHours(2)), (later.IssuedAt, later.ExpiresAt));
    }

    [Fact]
    public void A_token_names_the_branches_a_Run_pushes_only_when_it_pushes_and_the_branch_it_checks_out_only_when_it_reads_it()
    {
        var runId = Guid.NewGuid();
        RepositoryToken TokenFor(RepositoryTokenAsked asked)
        {
            var allowed = (RepositoryTokenAsking.Allowed)RepositoryTokenRules.Judge(asked);
            var grant = RepositoryTokenRules.Grant(runId, asked, allowed, null, Binding("acme/web"), Now, Now.AddHours(1));
            return RepositoryTokenRules.TokenOf(grant, ["acme/web"], allowed.Access, "ghs_token");
        }

        var integrator = TokenFor(Asked(Sandbox.IntegrationBranch, "sofa/DEMO-1", "sofa/DEMO-2"));
        var builder = TokenFor(Asked(Sandbox.OwnBranch));
        var reviewer = TokenFor(Asked(Sandbox.ReadOnlyOnItsBranch));

        Assert.Equal(("sofa/DEMO-1", null), (integrator.PushesTo, integrator.ChecksOut));
        Assert.Equal(["sofa/DEMO-2"], integrator.AlsoPushesTo!);
        Assert.Equal(("sofa/DEMO-1", null, null), (builder.PushesTo, builder.AlsoPushesTo, builder.ChecksOut));
        Assert.Equal((null, null, "sofa/DEMO-1"), (reviewer.PushesTo, reviewer.AlsoPushesTo, reviewer.ChecksOut));
        Assert.Equal(("ghs_token", Now.AddHours(1)), (reviewer.Token, reviewer.ExpiresAt));
    }
}
