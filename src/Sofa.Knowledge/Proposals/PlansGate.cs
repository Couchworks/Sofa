using Sofa.Contracts.Flow;

namespace Sofa.Knowledge.Proposals;

public sealed class PlansGate
{
    public required Guid WorkItemId { get; init; }

    public required Guid WorkspaceId { get; init; }

    public int PlansHeard { get; private set; }

    public Guid? LeftByRunId { get; private set; }

    public PlanGateOutcome? Outcome { get; private set; }

    public Guid? ByUserId { get; private set; }

    public List<Guid> HeldBack { get; private set; } = [];

    public DateTimeOffset? LeftAt { get; private set; }

    public uint Version { get; private set; }

    public void HearAPlan() => PlansHeard++;

    public bool Hear(PlanLeftItsGate left)
    {
        if (LeftByRunId == left.RunId)
        {
            return false;
        }

        (LeftByRunId, Outcome, ByUserId, HeldBack, LeftAt) = (left.RunId, left.Outcome, left.ByUserId, [.. left.HeldBack], left.At);
        return true;
    }

    public PlanLeftItsGate? LeftBy(Guid runId) =>
        LeftByRunId == runId ? new(WorkspaceId, WorkItemId, runId, Outcome!.Value, ByUserId, HeldBack, LeftAt!.Value) : null;
}
