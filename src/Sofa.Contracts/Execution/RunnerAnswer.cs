namespace Sofa.Contracts.Execution;

public sealed record RunnerAnswer(Guid? RunnerId, RunnerRefusal? Refusal, string? Problem)
{
    public static RunnerAnswer Done(Guid runnerId) => new(runnerId, null, null);

    public static RunnerAnswer Refused(RunnerRefusal refusal, string problem) => new(null, refusal, problem);
}
