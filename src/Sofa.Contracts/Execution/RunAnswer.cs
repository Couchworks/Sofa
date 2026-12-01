namespace Sofa.Contracts.Execution;

public sealed record RunAnswer(Guid? RunId, RunRefusal? Refusal, string? Problem)
{
    public static RunAnswer Done(Guid runId) => new(runId, null, null);

    public static RunAnswer Refused(RunRefusal refusal, string problem) => new(null, refusal, problem);
}
