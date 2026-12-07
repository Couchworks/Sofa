namespace Sofa.Notices.Usage;

public sealed record WorkspaceStanding(bool IsAdmin, IReadOnlyCollection<Guid> TeamIds)
{
    public static readonly WorkspaceStanding NotOfTheWorkspace = new(false, []);
}
