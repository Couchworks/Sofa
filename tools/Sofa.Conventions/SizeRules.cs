namespace Sofa.Conventions;

public static class SizeRules
{
    public const int Noticed = 250;
    public const int Warned = 500;
    public const int Failed = 1000;

    public static Level? LevelOf(int nonBlankLines) => nonBlankLines switch
    {
        > Failed => Level.Error,
        > Warned => Level.Warning,
        > Noticed => Level.Notice,
        _ => null,
    };

    public static string Over(Level level) => level switch
    {
        Level.Error => $"over {Failed}: split it by what it holds",
        Level.Warning => $"over {Warned}: look at splitting it",
        _ => $"over {Noticed}",
    };
}
