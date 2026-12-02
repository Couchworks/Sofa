using Sofa.Contracts.Flow;
using Sofa.Flow.Projects;

namespace Sofa.UnitTests.Flow.Projects;

public class PhaseConfigurationTests
{
    private static readonly Guid WorkspaceId = Guid.NewGuid();
    private static readonly Guid Lead = Guid.NewGuid();
    private static readonly Guid Simplest = Guid.NewGuid();
    private static readonly Guid Robust = Guid.NewGuid();
    private static readonly Guid Experience = Guid.NewGuid();
    private static readonly Guid Security = Guid.NewGuid();
    private static readonly Guid Correctness = Guid.NewGuid();
    private static readonly Guid AnotherProjectsAgent = Guid.NewGuid();
    private static readonly Guid[] TheProjectsAgents = [Lead, Simplest, Robust, Experience, Security, Correctness];

    private static ConfigurePhase Plan(
        IReadOnlyList<Guid>? panel = null, int? discussionRounds = null, int? fixRounds = null, Guid? cast = null) =>
        new(WorkspaceId, "DEMO", PhaseName.Plan, cast ?? Lead, Gate.Approve, Sandbox.ReadOnly, null, panel, discussionRounds, fixRounds);

    private static ConfigurePhase Review(IReadOnlyList<Guid>? panel = null, int? fixRounds = null, int? discussionRounds = null) =>
        new(WorkspaceId, "DEMO", PhaseName.Review, Lead, Gate.Auto, Sandbox.ReadOnlyOnItsBranch, null, panel, discussionRounds, fixRounds);

    private static ConfigurePhase Spec(IReadOnlyList<Guid>? panel = null) =>
        new(WorkspaceId, "DEMO", PhaseName.Spec, Lead, Gate.Approve, Sandbox.ReadOnly, null, panel);

    private static string? ProblemOf(ConfigurePhase command, Pattern pattern) =>
        ProjectRules.PhaseProblem("DEMO", pattern, command, TheProjectsAgents);

    [Fact]
    public void Plans_Panel_lowered_to_two_Planners_with_no_Discussion_rounds_is_taken()
    {
        Assert.Null(ProblemOf(Plan(panel: [Simplest, Robust], discussionRounds: 0), Pattern.Panel));
    }

    [Fact]
    public void Reviews_Panel_with_the_security_Reviewer_added_and_three_fix_rounds_is_taken()
    {
        Assert.Null(ProblemOf(Review(panel: [Robust, Experience, Security], fixRounds: 3), Pattern.ReviewAndTriage));
    }

    [Fact]
    public void A_Phase_changed_without_its_Panel_or_limits_keeps_them()
    {
        Assert.Null(ProblemOf(Plan(), Pattern.Panel));
        Assert.Null(ProblemOf(Spec(), Pattern.Solo));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void A_Panel_keeps_at_least_two_Agents(int agents)
    {
        Assert.Equal("A Panel keeps at least two Agents.", ProblemOf(Plan(panel: TheProjectsAgents[1..(1 + agents)]), Pattern.Panel));
    }

    [Fact]
    public void A_Panel_has_at_most_five_Agents()
    {
        Assert.Equal("A Panel has at most five Agents.",
            ProblemOf(Plan(panel: [Lead, Simplest, Robust, Experience, Security, Correctness]), Pattern.Panel));
    }

    [Fact]
    public void An_Agent_sits_in_a_Panel_once()
    {
        Assert.Equal("An Agent sits in a Panel once.", ProblemOf(Plan(panel: [Simplest, Simplest]), Pattern.Panel));
    }

    [Fact]
    public void A_Panel_casts_only_the_Projects_own_Agents()
    {
        Assert.Equal("Only Project DEMO's own Agents are cast in its Phases.",
            ProblemOf(Plan(panel: [Simplest, AnotherProjectsAgent]), Pattern.Panel));
        Assert.Equal("Only Project DEMO's own Agents are cast in its Phases.",
            ProblemOf(Plan(cast: AnotherProjectsAgent), Pattern.Panel));
    }

    [Fact]
    public void A_Solo_Phase_has_no_Panel()
    {
        Assert.Equal("Spec runs Solo: it has no Panel.", ProblemOf(Spec(panel: [Simplest, Robust]), Pattern.Solo));
        Assert.Null(ProblemOf(Spec(panel: []), Pattern.Solo));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Plans_Discussion_runs_zero_to_three_rounds(int rounds)
    {
        Assert.Null(ProblemOf(Plan(discussionRounds: rounds), Pattern.Panel));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void Plans_Discussion_runs_no_fewer_than_zero_or_more_than_three_rounds(int rounds)
    {
        Assert.Equal("Plan's Discussion runs 0 to 3 rounds.", ProblemOf(Plan(discussionRounds: rounds), Pattern.Panel));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void Review_runs_no_fewer_than_zero_or_more_than_three_fix_rounds(int rounds)
    {
        Assert.Equal("Review gives 0 to 3 fix rounds.", ProblemOf(Review(fixRounds: rounds), Pattern.ReviewAndTriage));
    }

    [Fact]
    public void Only_Plan_has_Discussion_rounds_and_only_Review_fix_rounds()
    {
        Assert.Equal("Only Plan has Discussion rounds.", ProblemOf(Review(discussionRounds: 1), Pattern.ReviewAndTriage));
        Assert.Equal("Only Review has fix rounds.", ProblemOf(Plan(fixRounds: 1), Pattern.Panel));
    }
}
