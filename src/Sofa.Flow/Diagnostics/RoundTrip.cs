namespace Sofa.Flow.Diagnostics;

public sealed record RoundTrip(Guid Id, DateTimeOffset StartedAt, DateTimeOffset? AnsweredAt)
{
    public bool Answered => AnsweredAt is not null;
}
