using Sofa.Execution.Runners;

namespace Sofa.Execution.Runs;

public abstract record RunnerChoice
{
    public sealed record Spend(Runner Runner) : RunnerChoice;

    public sealed record Wait(string Why) : RunnerChoice;
}
