namespace Sofa.Flow.WorkItems;

public sealed record UsersDecision(string? Refusal, IReadOnlyList<FlowStep> Steps)
{
    public static UsersDecision Refused(string why) => new(why, []);

    public static UsersDecision Taken(IReadOnlyList<FlowStep> steps) => new(null, steps);
}
