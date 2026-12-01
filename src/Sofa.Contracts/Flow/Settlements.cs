namespace Sofa.Contracts.Flow;

public static class Settlements
{
    public const string Fix = "fix";
    public const string FollowUp = "follow-up";
    public const string Dismiss = "dismiss";

    public static IReadOnlyList<string> Names { get; } = [Fix, FollowUp, Dismiss];

    public static Settlement? Named(string? name) => name?.Trim().ToLowerInvariant() switch
    {
        Fix => Settlement.Fix,
        FollowUp or "followup" or "follow_up" => Settlement.FollowUp,
        Dismiss => Settlement.Dismiss,
        _ => null,
    };

    public static string NameOf(Settlement settlement) => settlement switch
    {
        Settlement.Fix => Fix,
        Settlement.FollowUp => FollowUp,
        _ => Dismiss,
    };
}
