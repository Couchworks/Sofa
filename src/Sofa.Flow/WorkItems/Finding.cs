using Sofa.Contracts.Flow;

namespace Sofa.Flow.WorkItems;

public sealed class Finding
{
    public required Guid WorkItemId { get; init; }

    public required int Number { get; init; }

    public required int Round { get; init; }

    public required Guid RaisedByRunId { get; init; }

    public Guid? ReviewerId { get; init; }

    public required string Title { get; init; }

    public required string Detail { get; init; }

    public bool Blocking { get; init; }

    public string? File { get; init; }

    public int? FromLine { get; init; }

    public int? ToLine { get; init; }

    public required DateTimeOffset RaisedAt { get; init; }

    public Settlement? SettledAs { get; private set; }

    public string? Reason { get; private set; }

    public Guid? SettledByRunId { get; private set; }

    public Guid? SettledByUserId { get; private set; }

    public DateTimeOffset? SettledAt { get; private set; }

    public int? FixRound { get; set; }

    public string? FollowUpUrl { get; set; }

    public string? FollowUpKey { get; set; }

    public string? Place => File switch
    {
        null => null,
        { } file when FromLine is { } from && ToLine is { } to && to > from => $"{file}, lines {from} to {to}",
        { } file when FromLine is { } line => $"{file}, line {line}",
        { } file => file,
    };

    public bool IsAFixStillOpen => SettledAs == Settlement.Fix && FixRound is null;

    public void SettleByTheTriage(Settlement settledAs, string reason, Guid triageRunId, DateTimeOffset now)
    {
        SettledAs = settledAs;
        Reason = reason.Trim();
        SettledByRunId = triageRunId;
        SettledAt = now;
    }

    public void LeaveAsIs(Guid byUserId, int fixRounds, DateTimeOffset now)
    {
        Reason = $"Left as is by a User after {WorkItemReview.FixRoundsSaid(fixRounds)}. The triage had settled it as a fix: {Reason}";
        SettledAs = Settlement.FollowUp;
        SettledByUserId = byUserId;
        SettledAt = now;
    }

    public FindingDetails DetailsNaming(string? reviewerName) =>
        new(Number, Round, RaisedByRunId, ReviewerId, reviewerName, Title, Detail, Blocking, File, FromLine, ToLine, RaisedAt,
            SettledAs, Reason, SettledByRunId, SettledByUserId, SettledAt, FixRound, FollowUpUrl, FollowUpKey);
}
