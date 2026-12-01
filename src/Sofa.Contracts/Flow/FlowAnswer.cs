namespace Sofa.Contracts.Flow;

public sealed record FlowAnswer(FlowRefusal? Refusal, string? Problem)
{
    public static FlowAnswer Done { get; } = new(null, null);

    public static FlowAnswer Refused(FlowRefusal refusal, string problem) => new(refusal, problem);
}
