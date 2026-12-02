namespace Sofa.Notices.Inbox;

public static class InboxRules
{
    public const int LongestDetail = 2000;

    public static bool StillAwaited(HeardWait? heard) => heard?.SettledAt is null;

    public static string TitleOf(string workItemKey, string? rootKey, string title) =>
        rootKey is null ? $"{workItemKey}: {title}" : $"{workItemKey} of {rootKey}: {title}";
}
