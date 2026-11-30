using Sofa.Contracts.Flow;

namespace Sofa.Flow.WorkItems;

public sealed class WorkItemRun
{
    public required Guid RunId { get; init; }

    public required Guid WorkItemId { get; init; }

    public required PhaseName Phase { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public Guid? AgentId { get; init; }

    public PatternStep Step { get; init; } = PatternStep.Solo;

    public int PlaceInStep { get; init; }

    public int Round { get; init; }

    public bool InStep { get; set; }

    public Guid? RetryOf { get; init; }

    public string? EndedAs { get; set; }

    public DateTimeOffset? EndedAt { get; set; }

    public string? Outcome { get; set; }

    public Guid? AskedQuestionId { get; set; }

    public bool QuestionAnswered { get; set; }

    public string? NeedsAUserBecause { get; set; }

    public bool GoneOnWithout { get; set; }

    public List<PlannedChild>? Children { get; set; }

    public bool IsUnderWay => InStep && EndedAt is null;

    public bool HasGoneWrong => NeedsAUserBecause is not null && AskedQuestionId is null;

    public WorkItemRunDetails DetailsNaming(string? agentName) =>
        new(RunId, Phase, StartedAt, RetryOf, EndedAs, EndedAt, Step, AgentId, agentName, GoneOnWithout, Round);
}

public sealed class PhaseEnd
{
    public required Guid RunId { get; init; }

    public required Guid WorkItemId { get; init; }

    public required PhaseName Phase { get; init; }

    public required string Outcome { get; init; }

    public required Gate Gate { get; init; }

    public required PhaseEndStanding Standing { get; set; }

    public required DateTimeOffset EndedAt { get; init; }

    public bool RanOutOfRounds { get; init; }

    public Guid? DecidedByUserId { get; private set; }

    public string? Comment { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public void Decide(PhaseEndStanding standing, Guid byUserId, string? comment, DateTimeOffset at)
    {
        Standing = standing;
        DecidedByUserId = byUserId;
        Comment = comment;
        DecidedAt = at;
    }

    public PhaseEndDetails Details => new(RunId, Phase, Outcome, Gate, Standing, EndedAt, DecidedByUserId, Comment, DecidedAt, RanOutOfRounds);
}
