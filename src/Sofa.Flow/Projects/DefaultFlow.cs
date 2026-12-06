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

    public const string IntegratorInstructions =
        "You resolve conflicts between changes that were each built and reviewed on their own: you keep what each of them " +
        "meant to do working together, change nothing else, and prove it with the Project's tests.";

    public const string ShowcaserInstructions =
        "You show a finished change to the Users who will validate it: you open its Preview, take the steps a User would take " +
        "to see each acceptance criterion met, screenshot each, and write what you saw plainly, never claiming more than the Preview shows.";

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
        "you would choose and why; a new Run reads the answer. A Request detailed enough needs no Question. When the " +
        "Project keeps Knowledge, as the Brief then says, follow what its decisions decide and use its glossary's Terms " +
        "in the spec. Start your Contribution with a one-paragraph summary, which is posted on the Request's issue as the " +
        "spec's Report, then give the whole spec, and finish with `specified`. A User approves it, or sends it back with " +
        "a comment a new Run reads.";

    public const string PlanInstructions =
        "Write the plan for building what the spec asks for, or what the Request asks for when the Work Item has no spec: " +
        "the steps in order, the parts of the code each touches, how the change is tested, its risks, whether it fits one " +
        "pull request or splits into child Work Items of one pull request each, naming which builds on which, and the " +
        "Project's existing conventions it follows. Ground it in the code of the clones Sofa made. When the Project keeps " +
        "Knowledge, as the Brief then says, follow what its decisions decide and use its glossary's Terms in the plan, and " +
        "propose each new decision the plan makes in finish's `proposals` rather than marking it new in the plan. Start " +
        "your Contribution with a one-paragraph summary, which is posted on the Request's issue as the plan's Report, then " +
        "give the whole plan, and finish with `planned`.";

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
        "that changes the clone. Raise each issue you find as a Finding in finish's `findings`, with its title, its " +
        "detail, its place (a file and its lines) when it has one, and whether it is blocking: whether the change " +
        "shouldn't reach the main branch without it fixed. Raise none when you find none. When the Project keeps " +
        "Knowledge, as the Brief then says, follow what its decisions decide and use its glossary's Terms: a change going " +
        "against a decision, or naming a Term otherwise, is a Finding. Your Contribution says what you looked at and what " +
        "you found. Finish with `reviewed`.";

    public const string IntegrateInstructions =
        "Resolve the conflict Sofa names below, in the clone Sofa checked out on your own branch: merge the branch it names " +
        "into yours with `git merge`, resolve every conflict so both sides keep working as each meant to, run the Project's " +
        "tests, commit the merge and push your own branch. Never rebase or force-push, and open no pull request. Finish with " +
        "`integrated`: a Contribution saying what conflicted, how you resolved each part and what the tests showed.";

    public const string ShowcaseInstructions =
        "Show the change in its Preview, as a guide for the User who validates it. Read the spec and the plan with read_work_item, " +
        "and the change itself in the clone Sofa checked out on the Integration branch, with `git diff origin/HEAD...` or " +
        "`gh pr diff`, and run nothing that changes the clone. Make one check per acceptance criterion of the spec, or, without " +
        "a spec, per criterion you draw from the plan: where to look in the Preview, the steps that show it, and a screenshot " +
        "of what they show. Start your Contribution with a short summary of what changed, for a User about to open the " +
        "Preview, and finish with `showcased`, the checks in finish's `checks` and their screenshots attached.";

    public const string ValidateInstructions =
        "Validate has no Runs: a User judges the finished work in its Preview, with its Validation guide, and Accepts it or files a " +
        "Correction. The Project's Validation mode, or the Request's own, decides whether it merges into the main branch before or after.";

    public static string InstructionsFor(PhaseName phase) => phase switch
    {
        PhaseName.Triage => TriageInstructions,
        PhaseName.Spec => SpecInstructions,
        PhaseName.Plan => PlanInstructions,
        PhaseName.Implement => ImplementInstructions,
        PhaseName.Review => ReviewInstructions,
        PhaseName.Integrate => IntegrateInstructions,
        PhaseName.Showcase => ShowcaseInstructions,
        PhaseName.Validate => ValidateInstructions,
        _ => throw new ArgumentOutOfRangeException(nameof(phase), phase, "Sofa knows no such Phase."),
    };

    public static (IReadOnlyList<Agent> Agents, IReadOnlyList<Phase> Phases) For(
        Guid projectId, Guid workspaceId, Guid agentsOwnedByTeamId, DateTimeOffset now)
    {
        var agents = new DefaultAgents(projectId, workspaceId, agentsOwnedByTeamId, now);
        var triager = agents.Triager();
        var lead = agents.Lead();
        var builder = agents.Builder();
        var planners = agents.Planners();
        var (reviewers, securityReviewer) = agents.Reviewers();
        var integrator = agents.Integrator();
        var showcaser = agents.Showcaser();
        var phases = new DefaultPhases(projectId);

        return ([triager, lead, builder, .. planners, .. reviewers, securityReviewer, integrator, showcaser],
        [
            phases.For(PhaseName.Triage, triager, Gate.Auto, Sandbox.ReadOnly),
            phases.For(PhaseName.Spec, lead, Gate.Approve, Sandbox.ReadOnly),
            phases.For(PhaseName.Plan, lead, Gate.Approve, Sandbox.ReadOnly, planners),
            phases.For(PhaseName.Implement, builder, Gate.Auto, Sandbox.OwnBranch),
            phases.For(PhaseName.Review, lead, Gate.Auto, Sandbox.ReadOnlyOnItsBranch, reviewers),
            phases.For(PhaseName.Integrate, integrator, Gate.Auto, Sandbox.IntegrationBranch),
            phases.For(PhaseName.Showcase, showcaser, Gate.Auto, Sandbox.Showcase),
            phases.For(PhaseName.Validate, lead, Gate.Auto, Sandbox.ReadOnly),
        ]);
    }

    public static (IReadOnlyList<Agent> Agents, IReadOnlyList<Phase> Phases) FillInWhatAnOlderProjectLacks(
        IReadOnlyList<Agent> agents, IReadOnlyList<Phase> phases, DateTimeOffset now)
    {
        var plan = phases.SingleOrDefault(p => p.Name == PhaseName.Plan);
        var lacksPlanners = plan is { Pattern: Pattern.Solo };
        var lacksReview = plan is not null && phases.All(p => p.Name != PhaseName.Review);
        var lacksIntegrate = plan is not null && phases.All(p => p.Name != PhaseName.Integrate);
        var lacksShowcase = plan is not null && phases.All(p => p.Name != PhaseName.Showcase);
        var lacksValidate = plan is not null && phases.All(p => p.Name != PhaseName.Validate);
        if (!lacksPlanners && !lacksReview && !lacksIntegrate && !lacksShowcase && !lacksValidate)
        {
            return ([], []);
        }

        var lead = agents.FirstOrDefault(a => a.Role == AgentRole.Lead) ?? agents.Single(a => a.Id == plan!.CastAgentId);
        var defaults = new DefaultAgents(plan!.ProjectId, lead.WorkspaceId, lead.OwnerTeamId, now);
        var defaultPhases = new DefaultPhases(plan.ProjectId);
        var added = new List<Agent>();
        var addedPhases = new List<Phase>();
        if (lacksPlanners)
        {
            var planners = defaults.Planners();
            plan.Pattern = Pattern.Panel;
            plan.PanelAgentIds = [.. planners.Select(planner => planner.Id)];
            added.AddRange(planners);
        }

        if (lacksReview)
        {
            var (reviewers, securityReviewer) = defaults.Reviewers();
            added.AddRange([.. reviewers, securityReviewer]);
            addedPhases.Add(defaultPhases.For(PhaseName.Review, lead, Gate.Auto, Sandbox.ReadOnlyOnItsBranch, reviewers));
        }

        if (lacksIntegrate)
        {
            var integrator = defaults.Integrator();
            added.Add(integrator);
            addedPhases.Add(defaultPhases.For(PhaseName.Integrate, integrator, Gate.Auto, Sandbox.IntegrationBranch));
        }

        if (lacksShowcase)
        {
            var showcaser = defaults.Showcaser();
            added.Add(showcaser);
            addedPhases.Add(defaultPhases.For(PhaseName.Showcase, showcaser, Gate.Auto, Sandbox.Showcase));
        }

        if (lacksValidate)
        {
            addedPhases.Add(defaultPhases.For(PhaseName.Validate, lead, Gate.Auto, Sandbox.ReadOnly));
        }

        return (added, addedPhases);
    }

    private sealed class DefaultAgents(Guid projectId, Guid workspaceId, Guid ownedByTeamId, DateTimeOffset now)
    {
        public Agent Triager() => For(AgentRole.Triager, AgentModels.Haiku, TriagerInstructions);

        public Agent Lead() => For(AgentRole.Lead, AgentModels.Opus, LeadInstructions);

        public Agent Builder() => For(AgentRole.Builder, AgentModels.Opus, BuilderInstructions);

        public Agent Integrator() => For(AgentRole.Integrator, AgentModels.Sonnet, IntegratorInstructions);

        public Agent Showcaser() => For(AgentRole.Showcaser, AgentModels.Sonnet, ShowcaserInstructions);

        public IReadOnlyList<Agent> Planners() =>
        [
            For(AgentRole.Planner, AgentModels.Sonnet, SimplestPlannerInstructions, "Simplest Planner"),
            For(AgentRole.Planner, AgentModels.Opus, RobustPlannerInstructions, "Robust Planner"),
            For(AgentRole.Planner, AgentModels.Opus, ExperiencePlannerInstructions, "Experience Planner"),
        ];

        public (IReadOnlyList<Agent> InReviewsPanel, Agent ForAProjectToAdd) Reviewers() =>
        (
            [
                For(AgentRole.Reviewer, AgentModels.Opus, CorrectnessReviewerInstructions, "Correctness Reviewer"),
                For(AgentRole.Reviewer, AgentModels.Sonnet, StandardsReviewerInstructions, "Standards Reviewer"),
            ],
            For(AgentRole.Reviewer, AgentModels.Opus, SecurityReviewerInstructions, "Security Reviewer"));

        private Agent For(AgentRole role, string model, string instructions, string? name = null) => new()
        {
            Id = Guid.CreateVersion7(),
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            Name = name ?? role.ToString(),
            OwnerTeamId = ownedByTeamId,
            Role = role,
            Instructions = instructions,
            Vendor = Vendor.Anthropic,
            Model = model,
            CreatedAt = now,
        };
    }

    private sealed class DefaultPhases(Guid projectId)
    {
        public Phase For(PhaseName name, Agent cast, Gate gate, Sandbox sandbox, IReadOnlyList<Agent>? panel = null) => new()
        {
            ProjectId = projectId,
            Name = name,
            Position = (int)name,
            Pattern = panel is null ? Pattern.Solo : name == PhaseName.Review ? Pattern.ReviewAndTriage : Pattern.Panel,
            CastAgentId = cast.Id,
            PanelAgentIds = [.. (panel ?? []).Select(agent => agent.Id)],
            Gate = gate,
            Sandbox = sandbox,
            Instructions = InstructionsFor(name),
        };
    }
}
