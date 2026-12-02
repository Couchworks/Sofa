using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public static class TestWorkItems
{
    public static readonly DateTimeOffset Now = new(2026, 11, 28, 9, 0, 0, TimeSpan.Zero);
    public static readonly Guid Ada = Guid.NewGuid();
    public static readonly Guid Triager = Guid.NewGuid();
    public static readonly Guid Lead = Guid.NewGuid();
    public static readonly Guid Builder = Guid.NewGuid();
    public static readonly Guid SimplestPlanner = Guid.NewGuid();
    public static readonly Guid RobustPlanner = Guid.NewGuid();
    public static readonly Guid ExperiencePlanner = Guid.NewGuid();

    public static readonly FlowOfAProject TheDefaultFlow = new(
    [
        new PhaseInFlow(PhaseName.Triage, 0, Gate.Auto, Triager),
        new PhaseInFlow(PhaseName.Spec, 1, Gate.Approve, Lead),
        new PhaseInFlow(PhaseName.Plan, 2, Gate.Approve, Lead, Pattern.Panel, [SimplestPlanner, RobustPlanner, ExperiencePlanner]),
        new PhaseInFlow(PhaseName.Implement, 3, Gate.Auto, Builder),
    ]);

    public static readonly WorkItemPullRequest OpenPullRequest = new("acme/demo", 7, "https://github.com/acme/demo/pull/7", PullRequestState.Open, IntoDefaultBranch: true);

    public static WorkItem Opened(Guid? delegatingUserId) => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        Number = 1,
        Key = "DEMO-1",
        Title = "Add a dark mode toggle",
        RequestId = Guid.NewGuid(),
        RequestRepository = "acme/demo",
        RequestNumber = 12,
        RequestUrl = "https://github.com/acme/demo/issues/12",
        DelegatingUserId = delegatingUserId,
        OpenedAt = Now,
    };

    public static RunEnded Finishing(WorkItem workItem, string outcome) =>
        new(UnderWay(workItem)!.Value, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, RunState.Finished, null, null, null, outcome, null);

    public static RunEnded Asking(WorkItem workItem, Guid questionId) =>
        new(UnderWay(workItem)!.Value, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, RunState.Finished, null, null, null, null,
            new AskedQuestion(questionId, "Should the toggle follow the system setting by default?"));

    public static RunEnded GoneWrong(WorkItem workItem, RunState state, Guid? retriedBy = null, Guid? retryOf = null, Guid? runId = null) =>
        new(runId ?? UnderWay(workItem)!.Value, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, state, "Its container ended.",
            state == RunState.Refused ? RefusedAs.AgentNotRegistered : null, retriedBy, null, null, retryOf);

    public static Guid? UnderWay(WorkItem workItem) => workItem.RunsUnderWay.SingleOrDefault()?.RunId;

    public static RunEnded Finishing(WorkItem workItem, Guid runId, string outcome) =>
        new(runId, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, RunState.Finished, null, null, null, outcome, null);

    public static RunEnded GoneWrongFor(WorkItem workItem, Guid runId, RunState state, Guid? retriedBy = null) =>
        new(runId, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, state, "Its container ended.", null, retriedBy, null, null);

    public static RunEnded AskingFrom(WorkItem workItem, Guid runId, Guid questionId) =>
        new(runId, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, RunState.Finished, null, null, null, null,
            new AskedQuestion(questionId, "Which list should the filter apply to?"));

    public static WorkItem InPlansPanel()
    {
        var workItem = StartedOnTheFullTrack();
        workItem.HearRunEnded(Finishing(workItem, "specified"), TheDefaultFlow, Now);
        workItem.Approve(PhaseName.Spec, Ada, Now, TheDefaultFlow);
        return workItem;
    }

    public static Guid PanelRunOf(WorkItem workItem, Guid agentId) =>
        workItem.RunsUnderWay.Single(r => r.AgentId == agentId).RunId;

    public static WorkItem StartedOnTheFullTrack()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "full"), TheDefaultFlow, Now);
        return workItem;
    }

    public static WorkItem ImplementedOnTheSmallTrack()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "small"), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "planned"), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "implemented"), TheDefaultFlow, Now);
        return workItem;
    }

    public static WorkItem Synthesised(FlowOfAProject flow)
    {
        var workItem = StartedOnTheFullTrack();
        workItem.HearRunEnded(Finishing(workItem, "specified"), flow, Now);
        workItem.Approve(PhaseName.Spec, Ada, Now, flow);
        foreach (var planner in workItem.RunsUnderWay.ToList())
        {
            workItem.HearRunEnded(Finishing(workItem, planner.RunId, "planned"), flow, Now);
        }

        workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem)!.Value, "planned"), flow, Now);
        return workItem;
    }

    public static IReadOnlyList<FlowStep> Commenting(WorkItem workItem, FlowOfAProject flow, params string[] outcomes)
    {
        var steps = new List<FlowStep>();
        foreach (var (comment, outcome) in workItem.RunsUnderWay.ToList().Zip(outcomes))
        {
            steps.AddRange(workItem.HearRunEnded(Finishing(workItem, comment.RunId, outcome), flow, Now));
        }

        return steps;
    }

    public static FlowOfAProject DiscussingFor(int rounds) => new(
    [
        .. TheDefaultFlow.Phases.Where(p => p.Name != PhaseName.Plan),
        TheDefaultFlow.PhaseOf(PhaseName.Plan) with { DiscussionRounds = rounds },
    ]);
}
