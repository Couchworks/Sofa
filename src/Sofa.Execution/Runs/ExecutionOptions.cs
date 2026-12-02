namespace Sofa.Execution.Runs;

public sealed class ExecutionOptions
{
    public const string Section = "Execution";

    public string? ClientSecret { get; set; }

    public string? ConnectionsSecret { get; set; }
}
