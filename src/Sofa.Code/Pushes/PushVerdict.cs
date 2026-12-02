namespace Sofa.Code.Pushes;

public sealed record PushVerdict(bool Allowed, IReadOnlyList<Guid> RunsThatCouldHavePushed, string? Why)
{
    public static PushVerdict Allow { get; } = new(true, [], null);
}
