namespace Sofa.Flow.WorkItems;

public sealed record StackDecision(string? Refusal, IReadOnlyList<WorkItemSteps> Taken)
{
    public static StackDecision Refused(string why) => new(why, []);
}
