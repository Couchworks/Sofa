using System.ComponentModel;
using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

public sealed record RaisedFinding(
    [property: Description("A short title naming the issue.")] string Title,
    [property: Description("The issue in Markdown: what is wrong, why it matters, and what would put it right.")] string Detail,
    [property: Description("Whether the change shouldn't reach the main branch until it is fixed.")] bool Blocking,
    [property: Description("The file it is in, from the Repository's root, when it has a place; none otherwise.")] string? File = null,
    [property: Description("The first line of its place in the file, if it has lines.")] int? FromLine = null,
    [property: Description("The last line of its place in the file, if it has lines.")] int? ToLine = null);

public sealed record SettlementOfAFinding(
    [property: Description("The Finding's number, as the Brief lists it.")] int Finding,
    [property: Description("`fix`, `follow-up` or `dismiss`.")] string As,
    [property: Description("Why it is settled so, in Markdown.")] string Reason);

public sealed record FindingDetails(
    int Number,
    int Round,
    Guid RaisedByRunId,
    Guid? ReviewerId,
    string? ReviewerName,
    string Title,
    string Detail,
    bool Blocking,
    string? File,
    int? FromLine,
    int? ToLine,
    DateTimeOffset RaisedAt,
    Settlement? SettledAs,
    string? Reason,
    Guid? SettledByRunId,
    Guid? SettledByUserId,
    DateTimeOffset? SettledAt,
    int? FixRound,
    string? FollowUpUrl);

[JsonConverter(typeof(JsonStringEnumConverter<Settlement>))]
public enum Settlement
{
    Fix,
    FollowUp,
    Dismiss,
}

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

public static class FindingLimits
{
    public const int MostFindings = 30;
    public const int LongestTitle = 200;
    public const int LongestDetail = 10_000;
    public const int LongestFile = 500;
    public const int LongestReason = 2_000;
}

public sealed record FileFollowUp(
    Guid WorkspaceId, Guid RequestId, Guid WorkItemId, string WorkItemKey, int Finding, string Title, string Body);

public sealed record FollowUpFiled(Guid WorkspaceId, Guid WorkItemId, int Finding, string Url);
