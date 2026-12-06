using Sofa.Contracts.Flow;

namespace Sofa.Flow.Projects;

public static class EarlierDefaultInstructions
{
    public const string SpecBeforeKnowledge =
        "Write the spec of what the Request asks for: what changes for its users, what stays out, and numbered acceptance " +
        "criteria a reviewer can check one by one. Read the code the change touches in the clones Sofa made. When the " +
        "Request leaves open something you can't settle from the code, ask one Question with Sofa's ask tool, saying what " +
        "you would choose and why; a new Run reads the answer. A Request detailed enough needs no Question. Start your " +
        "Contribution with a one-paragraph summary, which is posted on the Request's issue as the spec's Report, then give " +
        "the whole spec, and finish with `specified`. A User approves it, or sends it back with a comment a new Run reads.";

    public const string PlanBeforeKnowledge =
        "Write the plan for building what the spec asks for, or what the Request asks for when the Work Item has no spec: " +
        "the steps in order, the parts of the code each touches, how the change is tested, its risks, whether it fits one pull " +
        "request or splits into child Work Items of one pull request each, naming which builds on which, and every decision " +
        "it makes, each marked as new or as following the Project's existing conventions. Ground it in the code of the " +
        "clones Sofa made. Start your Contribution with a one-paragraph summary, which is posted on the Request's issue as the " +
        "plan's Report, then give the whole plan, and finish with `planned`.";

    public const string PlanBeforeProposals =
        "Write the plan for building what the spec asks for, or what the Request asks for when the Work Item has no spec: " +
        "the steps in order, the parts of the code each touches, how the change is tested, its risks, whether it fits one " +
        "pull request or splits into child Work Items of one pull request each, naming which builds on which, and every " +
        "decision it makes, each marked as new or as following the Project's existing conventions. Ground it in the code " +
        "of the clones Sofa made. When the Project keeps Knowledge, as the Brief then says, follow what its decisions " +
        "decide and use its glossary's Terms in the plan. Start your Contribution with a one-paragraph summary, which is " +
        "posted on the Request's issue as the plan's Report, then give the whole plan, and finish with `planned`.";

    public const string ReviewBeforeKnowledge =
        "Review the change the Work Item's pull request makes, in the clone Sofa checked out on its branch: read its diff " +
        "against the main branch with `git diff origin/HEAD...` or `gh pr diff`, and the code around it, and run nothing " +
        "that changes the clone. Raise each issue you find as a Finding in finish's `findings`, with its title, its detail, " +
        "its place (a file and its lines) when it has one, and whether it is blocking: whether the change shouldn't reach " +
        "the main branch without it fixed. Raise none when you find none. Your Contribution says what you looked at and " +
        "what you found. Finish with `reviewed`.";

    public static IReadOnlyDictionary<PhaseName, IReadOnlyList<string>> All { get; } = new Dictionary<PhaseName, IReadOnlyList<string>>
    {
        [PhaseName.Spec] = [SpecBeforeKnowledge],
        [PhaseName.Plan] = [PlanBeforeKnowledge, PlanBeforeProposals],
        [PhaseName.Review] = [ReviewBeforeKnowledge],
    };

    public static IReadOnlyList<Phase> BringUpToDate(IEnumerable<Phase> phases)
    {
        var brought = phases.Where(phase => All.TryGetValue(phase.Name, out var earlier) && earlier.Contains(phase.Instructions)).ToList();
        foreach (var phase in brought)
        {
            phase.Instructions = DefaultFlow.InstructionsFor(phase.Name);
        }

        return brought;
    }
}
