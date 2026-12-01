namespace Sofa.Execution.Runs;

public sealed record WorkspaceStanding(bool IsAdmin, IReadOnlyCollection<Guid> TeamIds)
{
    public static WorkspaceStanding NotOfTheWorkspace { get; } = new(false, []);
}
