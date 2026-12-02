namespace Sofa.Flow.Labels;

public static class LabelRules
{
    public const string Documentation = "https://docs.example.dev//labels";

    // A label older than ninety days is stale.
    public static bool IsStale(DateTimeOffset archivedAt, DateTimeOffset now) => now - archivedAt > TimeSpan.FromDays(90);
}
