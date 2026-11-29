using Sofa.Contracts.Flow;
using Sofa.Flow.Projects;

namespace Sofa.Flow.Runs;

public sealed record PanelRun(Guid? RunId, string AgentName, string? Outcome);

public sealed record BriefOfARun(
    Project Project,
    WorkItems.WorkItem WorkItem,
    Phase Phase,
    Agent Agent,
    PatternStep Step = PatternStep.Solo,
    IReadOnlyList<PanelRun>? Panel = null,
    string? ResolvingConflictOf = null);

public static class Briefs
{
    public static string For(BriefOfARun run)
    {
        var (project, workItem, phase, agent, step, panel, resolvingConflictOf) = run;
        return $"""
            You are the {agent.Name} of Project {project.Key}, on a Run of its {phase.Name} Phase on Work Item {workItem.Key}: {workItem.Title}.{TrackOf(workItem.Track)}

            Sofa takes each Work Item through its Project's Flow one Phase at a time. Each Run does its part of its Phase and ends; the next Run knows only what earlier Runs wrote in their Contributions, the Questions they asked with their answers, and the comments of Users who sent a Phase back. So write your reasoning into your Contribution, not only your conclusion. Read your Work Item with Sofa's read_work_item tool first. End the Run with Sofa's finish tool, or, if you can't go on without a User's answer, with Sofa's ask tool; then stop. Its key, {workItem.Key}, starts the title of any pull request you open.

            ## As the {agent.Name}

            {agent.Instructions.Trim()}

            ## In the {phase.Name} Phase

            {phase.Instructions.Trim()}{StepOf(phase.Name, step, panel ?? [])}{ResolvingTheConflictOf(resolvingConflictOf)}
            """;
    }

    private static string StepOf(PhaseName phase, PatternStep step, IReadOnlyList<PanelRun> panel) => step switch
    {
        PatternStep.Panel => $"""


            ## On the {phase}'s Panel

            This Run is one of a Panel: {Together(panel.Select(r => $"the {r.AgentName}"))} each write a plan of their own at the same time, as you do. You don't read their plans, nor they yours, so plan as your own brief sees it rather than to agree. Once every Run of the Panel has ended, the Lead synthesises them into the one plan.
            """,
        PatternStep.Synthesis => $"""


            ## Synthesising the Panel's plans

            A Panel wrote its plans before this Run, each with a brief of its own:

            {string.Join('\n', panel.Select(PlanOf))}

            Read them among the Contributions of earlier Runs, and weigh them against each other and the code: keep, merge and discard their parts, giving your reasons for each, and say which plan each part of yours comes from. Your Contribution is the plan, written as the Phase asks, followed by what you kept, merged and discarded and why.
            """,
        _ => "",
    };

    private static string PlanOf(PanelRun run) =>
        run is { RunId: { } runId, Outcome: not null }
            ? $"- the {run.AgentName}'s plan, the Contribution of Run {runId}"
            : $"- the {run.AgentName}'s Run went wrong, and a User went on without it";

    private static string Together(IEnumerable<string> names)
    {
        var all = names.ToList();
        return all.Count switch
        {
            0 => "the other Planners",
            1 => all[0],
            _ => $"{string.Join(", ", all[..^1])} and {all[^1]}",
        };
    }

    private static string ResolvingTheConflictOf(string? pullRequest) =>
        pullRequest is null
            ? ""
            : $"""


              ## Resolving a conflict

              This Run is not the Phase's first: the work is done, and its pull request {pullRequest} conflicts with the main branch since another merge. Find the branch it merges into with `gh pr view {pullRequest} --json baseRefName`, then `git fetch origin` and `git merge origin/<that branch>` into your own branch. Resolve the conflict so both changes keep working, run the Project's tests, commit the merge and push your own branch. Open no new pull request: the one you pushed to is the Work Item's. Finish with `implemented`, saying in your Contribution how you resolved it.
              """;

    private static string TrackOf(Track? track) => track switch
    {
        Track.Small => " It is on the Small Track: it has no spec, and its plan is reviewed by a User afterwards.",
        Track.Full => " It is on the Full Track: a User approves its spec and its plan before the work goes on.",
        _ => "",
    };
}
