using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.UnitTests.Flow.WorkItems;

public abstract class TestWorkItems
{
    public static readonly DateTimeOffset Now = new(2026, 11, 28, 9, 0, 0, TimeSpan.Zero);
    public static readonly Guid Ada = Guid.NewGuid();
    public static readonly Guid Triager = Guid.NewGuid();
    public static readonly Guid Lead = Guid.NewGuid();
    public static readonly Guid Builder = Guid.NewGuid();
    public static readonly Guid SimplestPlanner = Guid.NewGuid();
    public static readonly Guid RobustPlanner = Guid.NewGuid();
    public static readonly Guid ExperiencePlanner = Guid.NewGuid();
    public static readonly Guid CorrectnessReviewer = Guid.NewGuid();
    public static readonly Guid StandardsReviewer = Guid.NewGuid();
    public static readonly Guid Integrator = Guid.NewGuid();
    public static readonly Guid Showcaser = Guid.NewGuid();

    public const string IntegrationBranch = "sofa/WEB-13";

    public static readonly FlowOfAProject TheDefaultFlow = new(
    [
        new PhaseInFlow(PhaseName.Triage, 0, Gate.Auto, Triager),
        new PhaseInFlow(PhaseName.Spec, 1, Gate.Approve, Lead),
        new PhaseInFlow(PhaseName.Plan, 2, Gate.Approve, Lead, Pattern.Panel, [SimplestPlanner, RobustPlanner, ExperiencePlanner]),
        new PhaseInFlow(PhaseName.Implement, 3, Gate.Auto, Builder),
    ]);

    public static readonly FlowOfAProject WithoutAReview = new(
    [
        new PhaseInFlow(PhaseName.Triage, 0, Gate.Auto, Triager),
        new PhaseInFlow(PhaseName.Spec, 1, Gate.Approve, Lead),
        new PhaseInFlow(PhaseName.Plan, 2, Gate.Approve, Lead),
        new PhaseInFlow(PhaseName.Implement, 3, Gate.Auto, Builder),
    ]);

    public static readonly FlowOfAProject WithAReview = new(
    [
        .. WithoutAReview.Phases,
        new PhaseInFlow(PhaseName.Review, 4, Gate.Auto, Lead, Pattern.ReviewAndTriage, [CorrectnessReviewer, StandardsReviewer]),
    ]);

    public static readonly FlowOfAProject WithAnIntegrate = new(
    [
        .. WithAReview.Phases,
        new PhaseInFlow(PhaseName.Integrate, 5, Gate.Auto, Integrator),
    ]);

    public static readonly FlowOfAProject WithAShowcase = new(
    [
        .. WithAnIntegrate.Phases,
        new PhaseInFlow(PhaseName.Showcase, 6, Gate.Auto, Showcaser),
    ], PreviewEnvironment: "preview");

    public static readonly FlowOfAProject WithAShowcaseButNoPreviews = WithAShowcase with { PreviewEnvironment = null };

    public static readonly FlowOfAProject Gated = WithAShowcase with { Phases = [.. WithAShowcase.Phases, new PhaseInFlow(PhaseName.Validate, 7, Gate.Auto, Lead)] };

    public static readonly FlowOfAProject Autonomous = Gated with { ValidationMode = ValidationMode.Autonomous };

    public static readonly FlowOfAProject GatedWithoutPreviews = Gated with { PreviewEnvironment = null };

    public static readonly PlannedChild SettingsPage = new("Settings page", "The page and its route.", ["A settings page opens from the header."]);
    public static readonly PlannedChild ThemeSwitch = new("Theme switch", "The switch between light and dark.", ["The theme switches at once."]);
    public static readonly PlannedChild FontSize = new("Font size", "The choice of font size.", ["The font size applies everywhere."], BlockedBy: [1]);

    public static readonly WorkItemPullRequest OpenPullRequest = new("acme/demo", 7, "https://github.com/acme/demo/pull/7", PullRequestState.Open, IntoDefaultBranch: true);

    public static readonly WorkItemPullRequest IntoTheMainBranch = OpenPullRequest with { BaseBranch = "main" };

    public static IReadOnlyList<FlowStep> ShowcasedAt(WorkItem root, string head, FlowOfAProject flow, IReadOnlyList<ShowcaseCheck>? checks = null)
    {
        root.Merge.HearPullRequest(IntoTheMainBranch, Now);
        root.Showcase.HearHead(head, flow, Now);
        Reviewed(root, flow);
        root.Showcase.HearPreview(new WorkItemPreview(PreviewState.Ready, head, "https://aaaa.web.pages.dev", null, null), flow, Now);
        return root.HearRunEnded(Finishing(root, "showcased") with { Checks = checks }, flow, Now);
    }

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

    public static WorkItem OpenedInWeb() => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        Number = 13,
        Key = "WEB-13",
        Title = "Add a settings page",
        RequestId = Guid.NewGuid(),
        RequestRepository = "acme/web",
        RequestNumber = 40,
        RequestUrl = "https://github.com/acme/web/issues/40",
        DelegatingUserId = Ada,
        OpenedAt = Now,
    };

    public static RunEnded Finishing(WorkItem workItem, string outcome, IReadOnlyList<PlannedChild>? children = null) =>
        new(UnderWay(workItem), workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, RunState.Finished, null, null, null, outcome, null,
            Children: children);

    public static RunEnded Asking(WorkItem workItem, Guid questionId) =>
        new(UnderWay(workItem), workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, RunState.Finished, null, null, null, null,
            new AskedQuestion(questionId, "Should the toggle follow the system setting by default?"));

    public static RunEnded GoneWrong(WorkItem workItem, RunState state, Guid? retriedBy = null, Guid? retryOf = null, Guid? runId = null) =>
        new(runId ?? UnderWay(workItem), workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, state, "Its container ended.",
            state == RunState.Refused ? RefusedAs.AgentNotRegistered : null, retriedBy, null, null, retryOf);

    public static Guid UnderWay(WorkItem workItem) => workItem.RunsUnderWay.First().RunId;

    public static RunEnded Finishing(WorkItem workItem, Guid runId, string outcome,
        IReadOnlyList<RaisedFinding>? findings = null, IReadOnlyList<SettlementOfAFinding>? settlements = null) =>
        new(runId, workItem.WorkspaceId, workItem.Id, workItem.Phase!.Value, RunState.Finished, null, null, null, outcome, null,
            Findings: findings, Settlements: settlements);

    public static WorkItem Planned(FlowOfAProject flow, params PlannedChild[] children)
    {
        var workItem = OpenedInWeb();
        workItem.Begin(flow, Now);
        workItem.HearRunEnded(Finishing(workItem, "full"), flow, Now);
        workItem.HearRunEnded(Finishing(workItem, "specified"), flow, Now);
        workItem.Approve(PhaseName.Spec, Ada, Now, flow);
        workItem.HearRunEnded(Finishing(workItem, "planned", children), flow, Now);
        return workItem;
    }

    public static (WorkItem Root, List<WorkItem> Children) Split(FlowOfAProject flow, params PlannedChild[] children)
    {
        var root = Planned(flow, children);
        root.Approve(PhaseName.Plan, Ada, Now, flow);
        return (root, [.. root.Split.Children(firstNumber: 14, Now)]);
    }

    public static WorkItemPullRequest PullRequestOf(WorkItem child, PullRequestState state = PullRequestState.Open, string into = IntegrationBranch) =>
        new("acme/web", 100 + child.Number, $"https://github.com/acme/web/pull/{100 + child.Number}", state, IntoDefaultBranch: into == "main", into);

    public static IReadOnlyList<FlowStep> Reviewed(WorkItem child, FlowOfAProject flow)
    {
        child.HearRunEnded(Finishing(child, "implemented"), flow, Now);
        var steps = new List<FlowStep>();
        foreach (var reviewer in child.RunsUnderWay.ToList())
        {
            steps.AddRange(child.HearRunEnded(new RunEnded(reviewer.RunId, child.WorkspaceId, child.Id, PhaseName.Review, RunState.Finished, null,
                null, null, "reviewed", null), flow, Now));
        }

        return steps;
    }

    public static WorkItem Queued(FlowOfAProject flow)
    {
        var (_, children) = Split(flow, SettingsPage, ThemeSwitch);
        var child = children[0];
        child.Begin(flow, Now);
        child.Merge.HearPullRequest(PullRequestOf(child), Now);
        Reviewed(child, flow);
        return child;
    }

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

    public static (Guid Simplest, Guid Robust, Guid Experience) PanelRunsOf(WorkItem workItem) =>
        (PanelRunOf(workItem, SimplestPlanner), PanelRunOf(workItem, RobustPlanner), PanelRunOf(workItem, ExperiencePlanner));

    public static WorkItem StartedOnTheFullTrack()
    {
        var workItem = Opened(Ada);
        workItem.Begin(TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, "full"), TheDefaultFlow, Now);
        return workItem;
    }

    public static WorkItem ImplementedOnTheSmallTrack()
    {
        var workItem = InImplementOnTheSmallTrack(Opened(Ada), TheDefaultFlow);
        workItem.HearRunEnded(Finishing(workItem, "implemented"), TheDefaultFlow, Now);
        return workItem;
    }

    public static WorkItem PlannedByThePanel(FlowOfAProject flow)
    {
        var workItem = InPlansPanel();
        foreach (var planner in workItem.RunsUnderWay.ToList())
        {
            workItem.HearRunEnded(Finishing(workItem, planner.RunId, "planned"), flow, Now);
        }

        return workItem;
    }

    public static WorkItem Synthesised(FlowOfAProject flow)
    {
        var workItem = PlannedByThePanel(flow);
        workItem.HearRunEnded(Finishing(workItem, UnderWay(workItem), "planned"), flow, Now);
        return workItem;
    }

    public static (Guid Simplest, Guid Robust, Guid Experience) PanelEndedWithTheRobustPlannersRunLost(WorkItem workItem, RunState? simplestGoneWrong = null)
    {
        var runs = PanelRunsOf(workItem);
        workItem.HearRunEnded(GoneWrongFor(workItem, runs.Robust, RunState.Lost), TheDefaultFlow, Now);
        workItem.HearRunEnded(
            simplestGoneWrong is { } state ? GoneWrongFor(workItem, runs.Simplest, state) : Finishing(workItem, runs.Simplest, "planned"), TheDefaultFlow, Now);
        workItem.HearRunEnded(Finishing(workItem, runs.Experience, "planned"), TheDefaultFlow, Now);
        return runs;
    }

    public static WorkItem InImplementOnTheSmallTrack(WorkItem workItem, FlowOfAProject flow)
    {
        workItem.Begin(flow, Now);
        workItem.HearRunEnded(Finishing(workItem, "small"), flow, Now);
        workItem.HearRunEnded(Finishing(workItem, "planned"), flow, Now);
        return workItem;
    }

    public static void AssertTheRootAwaitsItsPullRequestOnceItsLastChildIsDone(WorkItem root, IReadOnlyList<FlowStep> withOneLeft, IReadOnlyList<FlowStep> withNoneLeft, FlowOfAProject flow)
    {
        Assert.Empty(withOneLeft);
        Assert.Equal([new OpenRootPullRequest()], withNoneLeft);
        Assert.Equal(WorkItemState.AwaitsPullRequest, root.State);
        Assert.Empty(root.Split.HearChildrenDone(2, 2, flow, Now));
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
