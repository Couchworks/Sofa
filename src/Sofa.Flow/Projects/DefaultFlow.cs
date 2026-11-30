using Sofa.Contracts.Flow;

namespace Sofa.Flow.Projects;

public static class DefaultFlow
{
    public const string TriagerInstructions =
        "You judge how much of the Flow a Request needs, quickly, and always give your reasons.";

    public const string LeadInstructions =
        "You lead the design of the Work Item: you write its spec and its plan, triage what its Reviewers find, and ask a " +
        "User only what the Request, the code and the Project's conventions can't settle.";

    public const string BuilderInstructions =
        "You build what the plan says, with tests, in small commits, keeping to the Project's conventions, and you " +
        "screenshot anything visual you change.";

    public const string SimplestPlannerInstructions =
        "You plan the simplest change that does what is asked and works: the fewest parts touched, the Project's existing " +
        "ways reused, nothing built before it is needed. Say plainly what you leave out and why it can wait.";

    public const string RobustPlannerInstructions =
        "You plan a change that holds up and is ready to grow: its edge cases and failures, how it is tested, how it is " +
        "rolled out safely, and where the code will need to change next, so the change leaves room for it.";

    public const string ExperiencePlannerInstructions =
        "You plan from the experience of the people using the Project's software first: what they see and do, step by " +
        "step, its states such as empty, loading and failed, accessibility, and the wording, before how the code makes it so.";

    public const string CorrectnessReviewerInstructions =
        "You review whether the change does what it should and nothing it shouldn't: its logic, edge cases, error handling, " +
        "concurrency and data, and whether its tests would catch it breaking. Raise what is wrong, not what you would write otherwise.";

    public const string StandardsReviewerInstructions =
        "You review the change against its spec or plan and the Project's own standards: does it do all that was asked and no " +
        "more, and does it follow the Project's conventions, structure, naming and ways of testing, as its code and docs show them.";

    public const string SecurityReviewerInstructions =
        "You review the change for security: input reaching queries, commands, files or pages unchecked, secrets, " +
        "authentication and access, and dependencies. Raise only what an attacker could use, saying how.";

    public const string TriageInstructions =
        "Read the Request and pick its Track on your own: Small (no spec, and one plan that a User reviews afterwards " +
        "instead of approving first) for a small change whose intent is clear, or Full (a spec and a plan, each approved " +
        "by a User before the work goes on) for anything larger or less clear. Read the clones Sofa made if the code " +
        "helps you judge. Note in your Contribution any issue of the Repository this one may duplicate, any Request whose work " +
        "this one needs, and the Priority you would give it, for a User to act on. Ask no Question: finish with `small` " +
        "or `full`, giving your reasons.";

    public const string SpecInstructions =
        "Write the spec of what the Request asks for: what changes for its users, what stays out, and numbered acceptance " +
        "criteria a reviewer can check one by one. Read the code the change touches in the clones Sofa made. When the " +
        "Request leaves open something you can't settle from the code, ask one Question with Sofa's ask tool, saying what " +
        "you would choose and why; a new Run reads the answer. A Request detailed enough needs no Question. Start your " +
        "Contribution with a one-paragraph summary, which is posted on the Request's issue as the spec's Report, then give " +
        "the whole spec, and finish with `specified`. A User approves it, or sends it back with a comment a new Run reads.";

    public const string PlanInstructions =
        "Write the plan for building what the spec asks for, or what the Request asks for when the Work Item has no spec: " +
        "the steps in order, the parts of the code each touches, how the change is tested, its risks, and every decision " +
        "it makes, each marked as new or as following the Project's existing conventions. Ground it in the code of the " +
        "clones Sofa made. Start your Contribution with a one-paragraph summary, which is posted on the Request's issue as the " +
        "plan's Report, then give the whole plan, and finish with `planned`.";

    public const string ImplementInstructions =
        "Build the change the plan describes, in the clone Sofa checked out on your own branch: make the change with " +
        "tests, keeping to the plan and the Project's conventions, run what tests you can, commit, and push only your own " +
        "branch. Your container reaches only GitHub and Sofa, so build only what needs nothing downloaded. " +
        "If the change shows in the Project's software, start it with its own scripts (`npm run`, `npm start` or `node`) " +
        "or open its pages straight from your working copy, and screenshot what you changed with " +
        "`playwright screenshot <address> <file>.png` (`--color-scheme dark` and `--viewport-size` may help), saving it " +
        "in your working directory, outside the clone. Then open a pull request from your branch to the main branch with " +
        "`gh pr create --title … --body …` in the clone, its title " +
        "starting with the Work Item's key. Finish with `implemented`: a Contribution saying what you built and naming " +
        "the pull request's address, with your screenshots attached.";

    public const string ReviewInstructions =
        "Review the change the Work Item's pull request makes, in the clone Sofa checked out on its branch: read its diff " +
        "against the main branch with `git diff origin/HEAD...` or `gh pr diff`, and the code around it, and run nothing " +
        "that changes the clone. Raise each issue you find as a Finding in finish's `findings`, with its title, its detail, " +
        "its place (a file and its lines) when it has one, and whether it is blocking: whether the change shouldn't reach " +
        "the main branch without it fixed. Raise none when you find none. Your Contribution says what you looked at and " +
        "what you found. Finish with `reviewed`.";

    public static string InstructionsFor(PhaseName phase) => phase switch
    {
        PhaseName.Triage => TriageInstructions,
        PhaseName.Spec => SpecInstructions,
        PhaseName.Plan => PlanInstructions,
        PhaseName.Implement => ImplementInstructions,
        PhaseName.Review => ReviewInstructions,
        _ => throw new ArgumentOutOfRangeException(nameof(phase), phase, "Sofa knows no such Phase."),
    };

    public static (IReadOnlyList<Agent> Agents, IReadOnlyList<Phase> Phases) For(
        Guid projectId, Guid workspaceId, Guid agentsOwnedByTeamId, DateTimeOffset now)
    {
        Agent AgentFor(AgentRole role, string model, string instructions, string? name = null) => new()
        {
            Id = Guid.CreateVersion7(),
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            Name = name ?? role.ToString(),
            OwnerTeamId = agentsOwnedByTeamId,
            Role = role,
            Instructions = instructions,
            Vendor = Vendor.Anthropic,
            Model = model,
            CreatedAt = now,
        };

        var triager = AgentFor(AgentRole.Triager, AgentModels.Haiku, TriagerInstructions);
        var lead = AgentFor(AgentRole.Lead, AgentModels.Opus, LeadInstructions);
        var builder = AgentFor(AgentRole.Builder, AgentModels.Opus, BuilderInstructions);
        var simplestPlanner = AgentFor(AgentRole.Planner, AgentModels.Sonnet, SimplestPlannerInstructions, "Simplest Planner");
        var robustPlanner = AgentFor(AgentRole.Planner, AgentModels.Opus, RobustPlannerInstructions, "Robust Planner");
        var experiencePlanner = AgentFor(AgentRole.Planner, AgentModels.Opus, ExperiencePlannerInstructions, "Experience Planner");
        var correctnessReviewer = AgentFor(AgentRole.Reviewer, AgentModels.Opus, CorrectnessReviewerInstructions, "Correctness Reviewer");
        var standardsReviewer = AgentFor(AgentRole.Reviewer, AgentModels.Sonnet, StandardsReviewerInstructions, "Standards Reviewer");
        var securityReviewer = AgentFor(AgentRole.Reviewer, AgentModels.Opus, SecurityReviewerInstructions, "Security Reviewer");

        Phase PhaseFor(PhaseName name, Agent cast, Gate gate, Sandbox sandbox, params Agent[] panel) => new()
        {
            ProjectId = projectId,
            Name = name,
            Position = (int)name,
            Pattern = panel.Length == 0 ? Pattern.Solo : name == PhaseName.Review ? Pattern.ReviewAndTriage : Pattern.Panel,
            CastAgentId = cast.Id,
            PanelAgentIds = [.. panel.Select(planner => planner.Id)],
            Gate = gate,
            Sandbox = sandbox,
            Instructions = InstructionsFor(name),
        };

        return ([triager, lead, builder, simplestPlanner, robustPlanner, experiencePlanner, correctnessReviewer, standardsReviewer, securityReviewer],
        [
            PhaseFor(PhaseName.Triage, triager, Gate.Auto, Sandbox.ReadOnly),
            PhaseFor(PhaseName.Spec, lead, Gate.Approve, Sandbox.ReadOnly),
            PhaseFor(PhaseName.Plan, lead, Gate.Approve, Sandbox.ReadOnly, simplestPlanner, robustPlanner, experiencePlanner),
            PhaseFor(PhaseName.Implement, builder, Gate.Auto, Sandbox.OwnBranch),
            PhaseFor(PhaseName.Review, lead, Gate.Auto, Sandbox.ReadOnlyOnItsBranch, correctnessReviewer, standardsReviewer),
        ]);
    }
}
