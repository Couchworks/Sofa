namespace Sofa.Contracts.Execution;

public sealed record MapLevelAnswer(string? Problem)
{
    public static MapLevelAnswer Done => new(Problem: null);
}
