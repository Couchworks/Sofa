namespace Sofa.Execution.Runs;

public abstract record RunTokenOutcome
{
    public sealed record Issued(string Token, TimeSpan ValidFor) : RunTokenOutcome;

    public sealed record Refused(string Reason) : RunTokenOutcome;
}
