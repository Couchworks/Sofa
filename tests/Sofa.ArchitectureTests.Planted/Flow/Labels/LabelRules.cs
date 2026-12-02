namespace Sofa.Flow.Labels;

public static class LabelRules
{
    public static readonly TimeSpan StaleAfter = TimeSpan.FromDays(90);

    public static bool IsStale(Label label, DateTimeOffset now) => label.ArchivedAt is { } archived && now - archived > StaleAfter;

    public static bool IsStaleNow(Label label, TimeProvider time) => IsStale(label, time.GetUtcNow());
}
