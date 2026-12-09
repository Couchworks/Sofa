using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;

namespace Sofa.Execution.Runs;

public sealed class Run
{
    public required Guid Id { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required Guid ProjectId { get; init; }

    public required Guid WorkItemId { get; init; }

    public string? WorkItemKey { get; init; }

    public required PhaseName Phase { get; init; }

    public PatternStep Step { get; init; } = PatternStep.Solo;

    public List<int> FindingsToSettle { get; init; } = [];

    public List<RaisedFinding>? Findings { get; private set; }

    public List<SettlementOfAFinding>? Settlements { get; private set; }

    public List<PlannedChild>? Children { get; private set; }

    public List<ShowcaseCheck>? Checks { get; private set; }

    public bool KeepsKnowledge { get; init; }

    public Proposals? Proposals { get; private set; }

    public string? PreviewAddress { get; init; }

    public required Guid AgentId { get; init; }

    public required Level Level { get; init; }

    public Vendor? PinnedVendor { get; init; }

    public List<Vendor> VendorOrder { get; init; } = [];

    public Vendor? Vendor { get; private set; }

    public string? Model { get; private set; }

    public ReasoningEffort? ReasoningEffort { get; private set; }

    public required Sandbox Sandbox { get; init; }

    public required Guid DelegatingUserId { get; init; }

    public required Priority Priority { get; init; }

    public required string Brief { get; init; }

    public List<string> PackageHosts { get; init; } = [];

    public string? StartsFrom { get; init; }

    public List<string> AlsoPushes { get; init; } = [];

    public required int RetryLimit { get; init; }

    public required int RetriesLeft { get; init; }

    public int Attempt { get; init; } = 1;

    public Guid? RetryOf { get; init; }

    public Guid? RetriedBy { get; private set; }

    public RunState State { get; private set; } = RunState.Waiting;

    public string? Why { get; private set; }

    public RefusedAs? RefusedAs { get; private set; }

    public bool WaitsForRetry { get; private set; }

    public Guid? RunnerId { get; private set; }

    public string? Outcome { get; private set; }

    public Guid? QuestionId { get; private set; }

    public string? Question { get; private set; }

    public DateTimeOffset QueuedAt { get; init; }

    public DateTimeOffset? StartedAt { get; private set; }

    public DateTimeOffset? EndedAt { get; private set; }

    public bool EndedByItsAgent { get; private set; }

    public bool OutputEnded { get; private set; }

    public RunFigures? Figures { get; private set; }

    public uint Version { get; private set; }

    public string OwnBranch => OwnBranches.Of(WorkItemKey, Id);

    public bool HasEnded => State is not (RunState.Waiting or RunState.Running);

    public bool EndIsKnown => HasEnded && (OutputEnded || !EndedByItsAgent);

    public bool IsRetriedOnItsOwn => State is (RunState.Failed or RunState.Lost) && RetriesLeft > 0;

    public bool MayBeRetriedByAUser => State is (RunState.Failed or RunState.Lost or RunState.Refused or RunState.Stopped) && RetriedBy is null;

    public static Run From(StartRun start, DateTimeOffset now) => new()
    {
        Id = start.RunId,
        WorkspaceId = start.WorkspaceId,
        ProjectId = start.ProjectId,
        WorkItemId = start.WorkItemId,
        WorkItemKey = start.WorkItemKey,
        Phase = start.Phase,
        Step = start.Step,
        FindingsToSettle = [.. start.FindingsToSettle ?? []],
        AgentId = start.AgentId,
        Level = start.Level,
        PinnedVendor = start.PinnedVendor,
        VendorOrder = [.. start.VendorOrder],
        Sandbox = start.Sandbox,
        DelegatingUserId = start.DelegatingUserId,
        Priority = start.Priority,
        Brief = start.Brief,
        PackageHosts = [.. start.PackageHosts ?? []],
        StartsFrom = start.StartsFrom,
        AlsoPushes = [.. start.AlsoPushes ?? []],
        PreviewAddress = start.PreviewAddress,
        KeepsKnowledge = start.KeepsKnowledge,
        RetryLimit = start.RetryLimit,
        RetriesLeft = start.RetryLimit,
        QueuedAt = now,
    };

    public bool WaitBecause(string why)
    {
        if (State != RunState.Waiting || Why == why)
        {
            return false;
        }

        Why = why;
        return true;
    }

    public bool StartOn(Guid runnerId, MappedModel model, DateTimeOffset now)
    {
        if (State != RunState.Waiting)
        {
            return false;
        }

        State = RunState.Running;
        RunnerId = runnerId;
        Vendor = model.Vendor;
        Model = model.Model;
        ReasoningEffort = model.ReasoningEffort;
        Why = null;
        StartedAt = now;
        return true;
    }

    public AskedQuestion? Asked => QuestionId is { } questionId ? new AskedQuestion(questionId, Question!) : null;

    public bool Finish(
        string outcome,
        DateTimeOffset now,
        IReadOnlyList<RaisedFinding>? findings = null,
        IReadOnlyList<SettlementOfAFinding>? settlements = null,
        IReadOnlyList<PlannedChild>? children = null,
        IReadOnlyList<ShowcaseCheck>? checks = null,
        Proposals? proposals = null)
    {
        if (!EndWhileRunning(RunState.Finished, why: null, now))
        {
            return false;
        }

        EndedByItsAgent = true;
        Outcome = outcome;
        Findings = findings is { Count: > 0 } ? [.. findings] : null;
        Settlements = settlements is { Count: > 0 } ? [.. settlements] : null;
        Children = children is { Count: > 0 } ? [.. children] : null;
        Checks = checks is { Count: > 0 } ? [.. checks] : null;
        Proposals = proposals;
        return true;
    }

    public bool EndWithQuestion(Guid questionId, string question, DateTimeOffset now)
    {
        if (!EndWhileRunning(RunState.Finished, why: null, now))
        {
            return false;
        }

        EndedByItsAgent = true;
        QuestionId = questionId;
        Question = question;
        return true;
    }

    public bool EndOutput(RunFigures? figures)
    {
        if (OutputEnded)
        {
            return false;
        }

        var endWasKnown = EndIsKnown;
        OutputEnded = true;
        if (!endWasKnown)
        {
            Figures = figures;
        }

        return !endWasKnown;
    }

    public bool Fail(string why, DateTimeOffset now) => EndWhileRunning(RunState.Failed, why, now);

    public bool Lose(string why, DateTimeOffset now) => EndWhileRunning(RunState.Lost, why, now);

    public bool Refuse(RefusedAs refusedAs, string why, DateTimeOffset now)
    {
        if (HasEnded)
        {
            return false;
        }

        State = RunState.Refused;
        RefusedAs = refusedAs;
        Why = why;
        WaitsForRetry = true;
        EndedAt = now;
        return true;
    }

    public bool Stop(string why, DateTimeOffset now)
    {
        if (HasEnded)
        {
            return false;
        }

        State = RunState.Stopped;
        Why = why;
        EndedAt = now;
        return true;
    }

    public Run? RetryOnItsOwn(Guid retryId, DateTimeOffset now) =>
        IsRetriedOnItsOwn && RetriedBy is null ? RetriedAs(retryId, RetriesLeft - 1, now) : null;

    public Run? RetryForAUser(Guid retryId, DateTimeOffset now) =>
        MayBeRetriedByAUser ? RetriedAs(retryId, RetryLimit, now) : null;

    public RunEnded Ended => new(Id, WorkspaceId, WorkItemId, Phase, State, Why, RefusedAs, RetriedBy, Outcome, Asked, RetryOf, Findings, Settlements, Children, Checks,
        ProjectId, WorkItemKey, Proposals, Figures, Checks?.Count(check => check.Screenshot is not null) ?? 0, AgentId, RunnerId, EndedAt, Vendor, Model);

    public RunChanged Changed => new(Id, WorkspaceId, WorkItemId, State);

    public RunDetails Details => new(
        Id, WorkspaceId, ProjectId, WorkItemId, Phase, AgentId, Level, PinnedVendor, Vendor, Model, ReasoningEffort, Sandbox, DelegatingUserId, Priority, State, Why, RefusedAs,
        RunnerId, Attempt, RetriesLeft, RetryOf, RetriedBy, WaitsForRetry, Outcome, Asked, QueuedAt, StartedAt, EndedAt, Brief, Figures);

    private bool EndWhileRunning(RunState state, string? why, DateTimeOffset now)
    {
        if (State != RunState.Running)
        {
            return false;
        }

        State = state;
        Why = why;
        EndedAt = now;
        WaitsForRetry = state is (RunState.Failed or RunState.Lost) && RetriesLeft == 0;
        return true;
    }

    private Run RetriedAs(Guid retryId, int retriesLeft, DateTimeOffset now)
    {
        RetriedBy = retryId;
        WaitsForRetry = false;
        return new Run
        {
            Id = retryId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            WorkItemId = WorkItemId,
            WorkItemKey = WorkItemKey,
            Phase = Phase,
            Step = Step,
            FindingsToSettle = [.. FindingsToSettle],
            AgentId = AgentId,
            Level = Level,
            PinnedVendor = PinnedVendor,
            VendorOrder = [.. VendorOrder],
            Sandbox = Sandbox,
            DelegatingUserId = DelegatingUserId,
            Priority = Priority,
            Brief = Brief,
            PackageHosts = [.. PackageHosts],
            StartsFrom = StartsFrom,
            PreviewAddress = PreviewAddress,
            KeepsKnowledge = KeepsKnowledge,
            RetryLimit = RetryLimit,
            RetriesLeft = retriesLeft,
            Attempt = Attempt + 1,
            RetryOf = Id,
            QueuedAt = now,
        };
    }
}
