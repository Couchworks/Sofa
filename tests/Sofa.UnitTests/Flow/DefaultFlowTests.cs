using Sofa.Contracts.Flow;
using Sofa.Contracts.Identity;
using Sofa.Flow.Projects;

namespace Sofa.UnitTests.Flow;

public class DefaultFlowTests
{
    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly Guid WorkspaceId = Guid.NewGuid();
    private static readonly Guid TeamId = Guid.NewGuid();

    private static readonly (IReadOnlyList<Agent> Agents, IReadOnlyList<Phase> Phases) Default =
        DefaultFlow.For(ProjectId, WorkspaceId, TeamId, DateTimeOffset.UnixEpoch);

    [Fact]
    public void A_new_Project_goes_Triage_Spec_Plan_Implement_Review_with_Plan_a_Panel_of_three_Planners_and_Review_two_Reviewers_and_the_Leads_triage()
    {
        Assert.Equal([PhaseName.Triage, PhaseName.Spec, PhaseName.Plan, PhaseName.Implement, PhaseName.Review],
            Default.Phases.OrderBy(p => p.Position).Select(p => p.Name));
        Assert.Equal(
            [
                (PhaseName.Triage, Pattern.Solo), (PhaseName.Spec, Pattern.Solo), (PhaseName.Plan, Pattern.Panel), (PhaseName.Implement, Pattern.Solo),
                (PhaseName.Review, Pattern.ReviewAndTriage),
            ],
            Default.Phases.OrderBy(p => p.Position).Select(p => (p.Name, p.Pattern)));
        var plan = Default.Phases.Single(p => p.Name == PhaseName.Plan);
        Assert.Equal(["Simplest Planner", "Robust Planner", "Experience Planner"],
            plan.PanelAgentIds.Select(id => Default.Agents.Single(a => a.Id == id).Name));
        var review = Default.Phases.Single(p => p.Name == PhaseName.Review);
        Assert.Equal(["Correctness Reviewer", "Standards Reviewer"], review.PanelAgentIds.Select(id => Default.Agents.Single(a => a.Id == id).Name));
        Assert.All(Default.Phases.Where(p => p.Name is not (PhaseName.Plan or PhaseName.Review)), phase => Assert.Empty(phase.PanelAgentIds));
    }

    [Fact]
    public void The_security_Reviewer_is_an_Agent_of_every_new_Project_for_it_to_add_to_Reviews_Panel()
    {
        var security = Default.Agents.Single(a => a.Name == "Security Reviewer");

        Assert.DoesNotContain(security.Id, Default.Phases.SelectMany(p => p.PanelAgentIds.Append(p.CastAgentId)));
    }

    [Fact]
    public void Its_default_Agents_are_the_Triager_on_Haiku_the_Lead_and_Builder_on_Opus_and_the_Planners_and_Reviewers_by_their_briefs()
    {
        Assert.Equal(
            [
                ("Triager", AgentRole.Triager, "haiku"), ("Lead", AgentRole.Lead, "opus"), ("Builder", AgentRole.Builder, "opus"),
                ("Simplest Planner", AgentRole.Planner, "sonnet"), ("Robust Planner", AgentRole.Planner, "opus"),
                ("Experience Planner", AgentRole.Planner, "opus"),
                ("Correctness Reviewer", AgentRole.Reviewer, "opus"), ("Standards Reviewer", AgentRole.Reviewer, "sonnet"),
                ("Security Reviewer", AgentRole.Reviewer, "opus"),
            ],
            Default.Agents.Select(a => (a.Name, a.Role, a.Model)));
        Assert.All(Default.Agents, agent =>
        {
            Assert.Equal(Vendor.Anthropic, agent.Vendor);
            Assert.Equal(TeamId, agent.OwnerTeamId);
            Assert.NotEmpty(agent.Instructions);
        });
        Assert.Equal(3, Default.Agents.Where(a => a.Role == AgentRole.Planner).Select(a => a.Instructions).Distinct().Count());
        Assert.Equal(3, Default.Agents.Where(a => a.Role == AgentRole.Reviewer).Select(a => a.Instructions).Distinct().Count());
    }

    [Theory]
    [InlineData(PhaseName.Triage, AgentRole.Triager, Gate.Auto, Sandbox.ReadOnly)]
    [InlineData(PhaseName.Spec, AgentRole.Lead, Gate.Approve, Sandbox.ReadOnly)]
    [InlineData(PhaseName.Plan, AgentRole.Lead, Gate.Approve, Sandbox.ReadOnly)]
    [InlineData(PhaseName.Implement, AgentRole.Builder, Gate.Auto, Sandbox.OwnBranch)]
    [InlineData(PhaseName.Review, AgentRole.Lead, Gate.Auto, Sandbox.ReadOnlyOnItsBranch)]
    public void Each_Phase_casts_its_Agent_with_the_default_Flows_Gate_and_Sandbox(
        PhaseName name, AgentRole cast, Gate gate, Sandbox sandbox)
    {
        var phase = Default.Phases.Single(p => p.Name == name);

        Assert.Equal(cast, Default.Agents.Single(a => a.Id == phase.CastAgentId).Role);
        Assert.Equal(gate, phase.Gate);
        Assert.Equal(sandbox, phase.Sandbox);
    }

    [Fact]
    public void Each_default_Agent_is_registered_with_Identity_as_the_Teams()
    {
        var registrations = ProjectHandler.RegistrationsOf(Default.Agents).ToList();

        Assert.Equal(Default.Agents.Select(a => a.Id), registrations.Select(r => r.AgentId));
        Assert.All(registrations, registration =>
        {
            Assert.Equal(WorkspaceId, registration.WorkspaceId);
            Assert.Equal(AgentOwner.Team(TeamId), registration.Owner);
        });
    }
}
