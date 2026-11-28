using Sofa.Contracts.Flow;
using Sofa.Flow.Projects;

namespace Sofa.Flow.Runs;

public static class Briefs
{
    public static string For(Project project, WorkItems.WorkItem workItem, Phase phase, Agent agent, string? resolvingConflictOf = null) =>
        $"""
        You are the {agent.Role} of Project {project.Key}, on a Run of its {phase.Name} Phase on Work Item {workItem.Key}: {workItem.Title}.{TrackOf(workItem.Track)}

        Sofa takes each Work Item through its Project's Flow one Phase at a time, a Run at a time. Each Run does its Phase's part and ends; the next Run knows only what earlier Runs wrote in their Contributions, the Questions they asked with their answers, and the comments of Users who sent a Phase back. So write your reasoning into your Contribution, not only your conclusion. Read your Work Item with Sofa's read_work_item tool first. End the Run with Sofa's finish tool, or, if you can't go on without a User's answer, with Sofa's ask tool; then stop. Its key, {workItem.Key}, starts the title of any pull request you open.

        ## As the {agent.Role}

        {agent.Instructions.Trim()}

        ## In the {phase.Name} Phase

        {phase.Instructions.Trim()}{ResolvingTheConflictOf(resolvingConflictOf)}
        """;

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
