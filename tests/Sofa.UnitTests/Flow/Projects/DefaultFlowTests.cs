using Sofa.Contracts.Flow;
using Sofa.Contracts.Identity;
using Sofa.Flow.Projects;

namespace Sofa.UnitTests.Flow.Projects;

public class DefaultFlowTests
{
    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly Guid WorkspaceId = Guid.NewGuid();
    private static readonly Guid TeamId = Guid.NewGuid();

    private static readonly (IReadOnlyList<Agent> Agents, IReadOnlyList<Phase> Phases) Default =
        DefaultFlow.For(ProjectId, WorkspaceId, TeamId, DateTimeOffset.UnixEpoch);

    [Fact]
    public void A_new_Project_goes_Triage_Spec_Plan_Implement_Review_Integrate_Showcase_and_Validate_with_Plan_a_Panel_of_three_Planners_and_Review_two_Reviewers_and_the_Leads_triage()
    {
        Assert.Equal([PhaseName.Triage, PhaseName.Spec, PhaseName.Plan, PhaseName.Implement, PhaseName.Review, PhaseName.Integrate, PhaseName.Showcase,
                PhaseName.Validate],
            Default.Phases.OrderBy(p => p.Position).Select(p => p.Name));
        Assert.Equal(
            [
                (PhaseName.Triage, Pattern.Solo), (PhaseName.Spec, Pattern.Solo), (PhaseName.Plan, Pattern.Panel), (PhaseName.Implement, Pattern.Solo),
                (PhaseName.Review, Pattern.ReviewAndTriage), (PhaseName.Integrate, Pattern.Solo), (PhaseName.Showcase, Pattern.Solo),
                (PhaseName.Validate, Pattern.Solo),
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
    public void Its_default_Agents_are_the_Triager_at_Easy_the_Lead_and_Builder_at_Hard_the_Planners_and_Reviewers_by_their_briefs_and_the_Integrator_and_Showcaser_at_Medium_none_pinned()
    {
        Assert.Equal(
            [
                ("Triager", AgentRole.Triager, Level.Easy), ("Lead", AgentRole.Lead, Level.Hard), ("Builder", AgentRole.Builder, Level.Hard),
                ("Simplest Planner", AgentRole.Planner, Level.Medium), ("Robust Planner", AgentRole.Planner, Level.Hard),
                ("Experience Planner", AgentRole.Planner, Level.Hard),
                ("Correctness Reviewer", AgentRole.Reviewer, Level.Hard), ("Standards Reviewer", AgentRole.Reviewer, Level.Medium),
                ("Security Reviewer", AgentRole.Reviewer, Level.Hard), ("Integrator", AgentRole.Integrator, Level.Medium),
                ("Showcaser", AgentRole.Showcaser, Level.Medium),
            ],
            Default.Agents.Select(a => (a.Name, a.Role, a.Level)));
        Assert.All(Default.Agents, agent =>
        {
            Assert.Null(agent.PinnedVendor);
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
    [InlineData(PhaseName.Integrate, AgentRole.Integrator, Gate.Auto, Sandbox.IntegrationBranch)]
    [InlineData(PhaseName.Showcase, AgentRole.Showcaser, Gate.Auto, Sandbox.Showcase)]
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

    [Fact]
    public void A_Project_from_before_many_agents_gets_Plans_three_Planners_Review_with_its_two_Reviewers_and_the_security_Reviewer_to_add()
    {
        var (agents, phases) = BeforeManyAgents();

        var (added, addedPhases) = DefaultFlow.FillInWhatAnOlderProjectLacks(agents, phases, DateTimeOffset.UnixEpoch);

        var everyAgent = agents.Concat(added).ToList();
        string NameOf(Guid id) => everyAgent.Single(a => a.Id == id).Name;
        Assert.Equal(["Simplest Planner", "Robust Planner", "Experience Planner", "Correctness Reviewer", "Standards Reviewer", "Security Reviewer",
                "Integrator", "Showcaser"],
            added.Select(a => a.Name));
        Assert.All(added, agent => Assert.Equal((ProjectId, WorkspaceId, TeamId, AgentRegistrationState.Pending),
            (agent.ProjectId, agent.WorkspaceId, agent.OwnerTeamId, agent.Registration)));
        var plan = phases.Single(p => p.Name == PhaseName.Plan);
        Assert.Equal(Pattern.Panel, plan.Pattern);
        Assert.Equal(["Simplest Planner", "Robust Planner", "Experience Planner"], plan.PanelAgentIds.Select(NameOf));
        Assert.Equal("Lead", NameOf(plan.CastAgentId));
        Assert.Equal([PhaseName.Review, PhaseName.Integrate, PhaseName.Showcase, PhaseName.Validate], addedPhases.Select(p => p.Name));
        var review = addedPhases[0];
        Assert.Equal((PhaseName.Review, (int)PhaseName.Review, Pattern.ReviewAndTriage, Gate.Auto, Sandbox.ReadOnlyOnItsBranch, "Lead"),
            (review.Name, review.Position, review.Pattern, review.Gate, review.Sandbox, NameOf(review.CastAgentId)));
        Assert.Equal(["Correctness Reviewer", "Standards Reviewer"], review.PanelAgentIds.Select(NameOf));
        Assert.Equal((DefaultFlow.ReviewInstructions, 2), (review.Instructions, review.FixRounds));
        Assert.Equal(2, plan.DiscussionRounds);
    }

    [Fact]
    public void A_Project_whose_Plan_has_its_Panel_but_no_Review_gets_only_Review_and_the_Reviewers()
    {
        var (agents, phases) = BeforeManyAgents();
        var withPlanners = DefaultFlow.FillInWhatAnOlderProjectLacks(agents, phases, DateTimeOffset.UnixEpoch);
        var planners = agents.Concat(withPlanners.Agents).Where(a => a.Role == AgentRole.Planner).ToList();
        var withoutReview = phases.ToList();

        var (added, addedPhases) = DefaultFlow.FillInWhatAnOlderProjectLacks([.. agents, .. planners], withoutReview, DateTimeOffset.UnixEpoch);

        Assert.All(added, agent => Assert.Contains(agent.Role, new[] { AgentRole.Reviewer, AgentRole.Integrator, AgentRole.Showcaser }));
        Assert.Equal([PhaseName.Review, PhaseName.Integrate, PhaseName.Showcase, PhaseName.Validate], addedPhases.Select(p => p.Name));
    }

    [Fact]
    public void A_Project_from_milestone_3a_gets_the_Integrator_at_Medium_cast_in_Integrate_and_nothing_else()
    {
        var (agents, phases) = DefaultFlow.For(ProjectId, WorkspaceId, TeamId, DateTimeOffset.UnixEpoch);
        var before = agents.Where(a => a.Role != AgentRole.Integrator).ToList();
        var phasesBefore = phases.Where(p => p.Name != PhaseName.Integrate).ToList();

        var (added, addedPhases) = DefaultFlow.FillInWhatAnOlderProjectLacks(before, phasesBefore, DateTimeOffset.UnixEpoch);

        var integrator = Assert.Single(added);
        Assert.Equal(("Integrator", AgentRole.Integrator, Level.Medium, DefaultFlow.IntegratorInstructions, AgentRegistrationState.Pending),
            (integrator.Name, integrator.Role, integrator.Level, integrator.Instructions, integrator.Registration));
        Assert.Equal((ProjectId, WorkspaceId, TeamId), (integrator.ProjectId, integrator.WorkspaceId, integrator.OwnerTeamId));
        var integrate = Assert.Single(addedPhases);
        Assert.Equal((PhaseName.Integrate, (int)PhaseName.Integrate, Pattern.Solo, Gate.Auto, Sandbox.IntegrationBranch, integrator.Id),
            (integrate.Name, integrate.Position, integrate.Pattern, integrate.Gate, integrate.Sandbox, integrate.CastAgentId));
        Assert.Equal(DefaultFlow.IntegrateInstructions, integrate.Instructions);
        Assert.Empty(integrate.PanelAgentIds);
    }

    [Fact]
    public void A_Project_from_milestone_3b_gets_the_Showcaser_at_Medium_cast_in_Showcase_at_Gate_Auto_and_nothing_else()
    {
        var (agents, phases) = DefaultFlow.For(ProjectId, WorkspaceId, TeamId, DateTimeOffset.UnixEpoch);
        var before = agents.Where(a => a.Role != AgentRole.Showcaser).ToList();
        var phasesBefore = phases.Where(p => p.Name != PhaseName.Showcase).ToList();

        var (added, addedPhases) = DefaultFlow.FillInWhatAnOlderProjectLacks(before, phasesBefore, DateTimeOffset.UnixEpoch);

        var showcaser = Assert.Single(added);
        Assert.Equal(("Showcaser", AgentRole.Showcaser, Level.Medium, DefaultFlow.ShowcaserInstructions, AgentRegistrationState.Pending),
            (showcaser.Name, showcaser.Role, showcaser.Level, showcaser.Instructions, showcaser.Registration));
        var showcase = Assert.Single(addedPhases);
        Assert.Equal((PhaseName.Showcase, (int)PhaseName.Showcase, Pattern.Solo, Gate.Auto, Sandbox.Showcase, showcaser.Id, DefaultFlow.ShowcaseInstructions),
            (showcase.Name, showcase.Position, showcase.Pattern, showcase.Gate, showcase.Sandbox, showcase.CastAgentId, showcase.Instructions));
    }

    [Fact]
    public void A_Project_from_milestone_4a_gets_Validate_with_no_Agent_of_its_own_and_nothing_else()
    {
        var (agents, phases) = DefaultFlow.For(ProjectId, WorkspaceId, TeamId, DateTimeOffset.UnixEpoch);
        var phasesBefore = phases.Where(p => p.Name != PhaseName.Validate).ToList();

        var (added, addedPhases) = DefaultFlow.FillInWhatAnOlderProjectLacks(agents, phasesBefore, DateTimeOffset.UnixEpoch);

        Assert.Empty(added);
        var validate = Assert.Single(addedPhases);
        Assert.Equal((PhaseName.Validate, (int)PhaseName.Validate, Pattern.Solo, Gate.Auto, "Lead", DefaultFlow.ValidateInstructions),
            (validate.Name, validate.Position, validate.Pattern, validate.Gate, agents.Single(a => a.Id == validate.CastAgentId).Name, validate.Instructions));
    }

    [Fact]
    public void A_Project_whose_Integrate_Phase_a_User_recast_gets_no_second_Integrator()
    {
        var (agents, phases) = DefaultFlow.For(ProjectId, WorkspaceId, TeamId, DateTimeOffset.UnixEpoch);
        var withoutTheIntegrator = agents.Where(a => a.Role != AgentRole.Integrator).ToList();
        phases.Single(p => p.Name == PhaseName.Integrate).CastAgentId = withoutTheIntegrator.Single(a => a.Role == AgentRole.Builder).Id;

        var (added, addedPhases) = DefaultFlow.FillInWhatAnOlderProjectLacks(withoutTheIntegrator, phases, DateTimeOffset.UnixEpoch);

        Assert.Empty(added);
        Assert.Empty(addedPhases);
    }

    [Fact]
    public void A_Project_made_with_the_default_Flow_lacks_nothing()
    {
        var (added, addedPhases) = DefaultFlow.FillInWhatAnOlderProjectLacks(Default.Agents, Default.Phases, DateTimeOffset.UnixEpoch);

        Assert.Empty(added);
        Assert.Empty(addedPhases);
    }

    private static (List<Agent> Agents, List<Phase> Phases) BeforeManyAgents()
    {
        var (agents, phases) = DefaultFlow.For(ProjectId, WorkspaceId, TeamId, DateTimeOffset.UnixEpoch);
        var older = agents.Where(a => a.Role is AgentRole.Triager or AgentRole.Lead or AgentRole.Builder).ToList();
        foreach (var agent in older)
        {
            agent.HeardFromIdentity(AgentRegistrationAnswer.Accepted(agent.Id));
        }

        var olderPhases = phases.Where(p => p.Name is not (PhaseName.Review or PhaseName.Integrate or PhaseName.Showcase or PhaseName.Validate)).ToList();
        var plan = olderPhases.Single(p => p.Name == PhaseName.Plan);
        plan.Pattern = Pattern.Solo;
        plan.PanelAgentIds = [];
        return (older, olderPhases);
    }

    [Theory]
    [InlineData(PhaseName.Spec)]
    [InlineData(PhaseName.Plan)]
    [InlineData(PhaseName.Review)]
    public void Spec_Plan_and_Review_ask_the_Agent_to_follow_what_is_decided_and_use_the_glossarys_Terms(PhaseName phase)
    {
        var instructions = DefaultFlow.InstructionsFor(phase);

        Assert.Contains("follow what its decisions decide", instructions);
        Assert.Contains("glossary's Terms", instructions);
    }

    [Fact]
    public void Plans_instructions_ask_for_new_decisions_in_finishs_proposals_not_marked_new_in_the_plan()
    {
        Assert.DoesNotContain("marked as new", DefaultFlow.PlanInstructions);
        Assert.Contains("finish's `proposals`", DefaultFlow.PlanInstructions);
    }

    public static TheoryData<PhaseName, string> EarlierDefaults =>
        new(EarlierDefaultInstructions.All.SelectMany(earlier => earlier.Value.Select(instructions => (earlier.Key, instructions))));

    [Theory]
    [MemberData(nameof(EarlierDefaults))]
    public void A_Phase_of_an_older_Project_still_on_earlier_default_instructions_gets_the_new_ones(PhaseName phase, string earlier)
    {
        var older = Default.Phases.Single(p => p.Name == phase);
        older.Instructions = earlier;

        Assert.Equal([phase], EarlierDefaultInstructions.BringUpToDate([older]).Select(p => p.Name));
        Assert.Equal(DefaultFlow.InstructionsFor(phase), older.Instructions);
    }

    [Fact]
    public void A_Phase_whose_instructions_a_User_changed_keeps_them()
    {
        var changed = Default.Phases.Single(p => p.Name == PhaseName.Spec);
        changed.Instructions = "Write a short spec.";

        Assert.Empty(EarlierDefaultInstructions.BringUpToDate([changed]));
        Assert.Equal("Write a short spec.", changed.Instructions);
    }
}
