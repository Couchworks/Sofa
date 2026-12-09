using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sofa.Contracts.Code;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;
using Sofa.Flow.Data;
using Sofa.Flow.Projects;
using Sofa.Flow.Reports;
using Sofa.Flow.Runs;
using Wolverine;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.Flow.WorkItems;

public sealed class WorkItemMoves(FlowDb db, TimeProvider time, IOptions<PreviewOptions> previews, ILogger<WorkItemMoves> logger)
{
    public DateTimeOffset Now => time.GetUtcNow();

    public Task<WorkItem?> FindAsync(Guid workspaceId, Guid workItemId, CancellationToken cancellation) =>
        WithItsRunsAndPhaseEnds().SingleOrDefaultAsync(w => w.Id == workItemId && w.WorkspaceId == workspaceId, cancellation);

    public async Task<WorkItem?> FindAsync(Guid workspaceId, string projectKey, string workItemKey, CancellationToken cancellation)
    {
        var project = await db.Projects.AsNoTracking().OfKeyAsync(workspaceId, projectKey, cancellation);
        return project is null
            ? null
            : await WithItsRunsAndPhaseEnds().SingleOrDefaultAsync(
                w => w.ProjectId == project.Id && w.Key == workItemKey.Trim().ToUpperInvariant(), cancellation);
    }

    public Task<List<WorkItem>> RootsWaitingInValidateAsync(Guid projectId, CancellationToken cancellation) =>
        WithItsRunsAndPhaseEnds()
            .Where(w => w.ProjectId == projectId && w.ParentId == null && w.Phase == PhaseName.Validate
                && (w.State == WorkItemState.AwaitsValidation || w.State == WorkItemState.QueuedToMerge))
            .ToListAsync(cancellation);

    public Task<WorkItem?> FirstRootOfAsync(Guid workspaceId, Guid requestId, CancellationToken cancellation) =>
        WithItsRunsAndPhaseEnds().SingleOrDefaultAsync(
            w => w.WorkspaceId == workspaceId && w.RequestId == requestId && w.ParentId == null && w.FollowsUp == null, cancellation);

    public Task<List<WorkItem>> RootsOfAsync(Guid workspaceId, Guid requestId, CancellationToken cancellation) =>
        WithItsRunsAndPhaseEnds().Where(w => w.WorkspaceId == workspaceId && w.RequestId == requestId && w.ParentId == null).OrderBy(w => w.Number)
            .ToListAsync(cancellation);

    public Task<WorkItem?> RootInProjectAsync(Guid projectId, string key, CancellationToken cancellation) =>
        WithItsRunsAndPhaseEnds().SingleOrDefaultAsync(w => w.ProjectId == projectId && w.Key == key && w.ParentId == null, cancellation);

    public async Task<IReadOnlyList<BlockingRequest>> BlockersOfAsync(WorkItem root, CancellationToken cancellation) =>
        [.. (await BlockingRootsOfAsync(root, cancellation)).Select(BlockingRequest.Of)];

    public async Task<IReadOnlyList<WorkItem>> StackBelowAsync(WorkItem root, CancellationToken cancellation)
    {
        if (root.IsAFollowUp)
        {
            return [];
        }

        var projectId = root.ProjectId;
        var roots = await db.WorkItems.AsNoTracking().Where(w => w.ProjectId == projectId && w.ParentId == null && w.FollowsUp == null).ToListAsync(cancellation);
        Guid[] below = [.. RequestStacks.Below(root, roots).Select(w => w.Id)];
        return await WithItsRunsAndPhaseEnds().Where(w => below.Contains(w.Id)).OrderBy(w => w.Number).ToListAsync(cancellation);
    }

    public Task<List<WorkItem>> AcceptedWithAsync(Guid projectId, string upperKey, CancellationToken cancellation) =>
        WithItsRunsAndPhaseEnds().Where(w => w.ProjectId == projectId && w.ParentId == null && w.AcceptedWith == upperKey).ToListAsync(cancellation);

    private Task<List<WorkItem>> BlockingRootsOfAsync(WorkItem root, CancellationToken cancellation)
    {
        Guid[] blockedBy = [.. root.BlockedByRequests];
        var projectId = root.ProjectId;
        return db.WorkItems.AsNoTracking()
            .Where(w => w.ProjectId == projectId && w.ParentId == null && w.FollowsUp == null && blockedBy.Contains(w.RequestId))
            .OrderBy(w => w.Number)
            .ToListAsync(cancellation);
    }

    public Task<List<WorkItem>> ChildrenToMoveAsync(WorkItem root, CancellationToken cancellation) =>
        WithItsRunsAndPhaseEnds().Where(w => w.ParentId == root.Id).OrderBy(w => w.Number).ToListAsync(cancellation);

    public async Task<(FlowAnswer, OutgoingMessages)> DecideAsync(
        Guid workspaceId, string projectKey, string workItemKey, Func<WorkItem, FlowOfAProject, UsersDecision> decide, CancellationToken cancellation)
    {
        if (await FindAsync(workspaceId, projectKey, workItemKey, cancellation) is not { } workItem)
        {
            return NoSuchWorkItem;
        }

        var decision = decide(workItem, await FlowOfAsync(workItem.ProjectId, cancellation));
        return decision.Refusal is { } refusal
            ? (FlowAnswer.Refused(FlowRefusal.Invalid, refusal), [])
            : (FlowAnswer.Done, await MessagesForAsync(workItem, decision.Steps, cancellation));
    }

    public static (FlowAnswer, OutgoingMessages) NoSuchWorkItem =>
        (FlowAnswer.Refused(FlowRefusal.NotFound, "The Workspace has no such Work Item."), []);

    public async Task<FlowOfAProject> FlowOfAsync(Guid projectId, CancellationToken cancellation) =>
        new(await db.Phases.AsNoTracking().Where(p => p.ProjectId == projectId)
                .Select(p => new PhaseInFlow(p.Name, p.Position, p.Gate, p.CastAgentId, p.Pattern, p.PanelAgentIds, p.DiscussionRounds, p.FixRounds))
                .ToListAsync(cancellation),
            await db.Projects.AsNoTracking().Where(p => p.Id == projectId).Select(p => p.PreviewEnvironment).SingleOrDefaultAsync(cancellation),
            await db.Projects.AsNoTracking().Where(p => p.Id == projectId).Select(p => p.ValidationMode).SingleOrDefaultAsync(cancellation));

    public async Task<OutgoingMessages> MessagesForAsync(WorkItem workItem, IReadOnlyList<FlowStep> steps, CancellationToken cancellation)
    {
        var messages = new OutgoingMessages();
        var project = await db.Projects.AsNoTracking().SingleAsync(p => p.Id == workItem.ProjectId, cancellation);
        foreach (var step in steps)
        {
            switch (step)
            {
                case EnterPhase entered:
                    messages.Add(new WorkItemEnteredPhase(workItem.Id, workItem.WorkspaceId, workItem.RequestId, workItem.Key, entered.Phase, workItem.IsAChild));
                    if (entered.Phase == PhaseName.Validate && !workItem.IsAChild)
                    {
                        messages.Add(new BlockingRequestMoved(workItem.WorkspaceId, workItem.ProjectId, workItem.RequestId, HeadMoved: false));
                    }

                    break;
                case StartRunOf start:
                    messages.Add(await StartRunAsync(project, workItem, start, cancellation));
                    break;
                case ReportPhase report:
                    messages.Add(new ReportPhaseOnRequest(workItem.WorkspaceId, workItem.Id, report.Phase, report.RunId));
                    break;
                case ReportMerged merged:
                    messages.Add(new PostMergeReport(workItem.RequestId, workItem.Key, merged.PullRequest.Url, workItem.Validation,
                        workItem.AcceptedByUserId, workItem.AcceptedByGitHubLogin, workItem.IsAFollowUp));
                    break;
                case ReportValidation validation:
                    messages.Add(new PostValidationReport(workItem.RequestId, workItem.Key, validation.Kind, validation.Head, validation.ByUserId, null,
                        validation.With, validation.AfterItsMerge));
                    break;
                case Unqueue unqueueing:
                    messages.Add(new TakeOffTheMergeQueue(workItem.WorkspaceId, workItem.ProjectId, workItem.Key, unqueueing.PullRequest.Repository,
                        unqueueing.PullRequest.Number));
                    break;
                case CloseTheIssueOnMerge closing:
                    if (closing.Issue is not null || !await OtherRootsStillOpenAsync(workItem, cancellation))
                    {
                        messages.Add(new NameTheIssueToClose(workItem.WorkspaceId, workItem.ProjectId, workItem.Key, closing.PullRequest.Repository,
                            closing.PullRequest.Number, closing.Issue ?? workItem.Request));
                    }

                    break;
                case AwaitUser awaiting:
                    messages.Add(new WorkItemAwaitsUser(awaiting.WaitId, workItem.WorkspaceId, workItem.ProjectId, project.Key,
                        workItem.Id, workItem.Key, workItem.Title, workItem.DelegatingUserId!.Value, awaiting.Kind, awaiting.Why,
                        awaiting.Url, Now, await RootKeyOfAsync(workItem, cancellation)));
                    break;
                case LeaveThePlansGate leaving when project.Knowledge is not null:
                    messages.Add(new PlanLeftItsGate(workItem.WorkspaceId, workItem.Id, leaving.RunId, leaving.Outcome, leaving.ByUserId, leaving.HeldBack, Now));
                    break;
                case FlowStep.StopAwaiting stopped:
                    messages.Add(new WorkItemNoLongerAwaitsUser(stopped.WaitId, workItem.WorkspaceId, workItem.Id, Now));
                    break;
                case ReachMainBranch:
                    messages.AddRange(await ReachedTheMainBranchAsync(workItem, cancellation));
                    break;
                case FileTheCorrection filing:
                    messages.Add(new FileCorrection(workItem.WorkspaceId, workItem.RequestId, workItem.Key, filing.WhatToChange, filing.FailedChecks,
                        filing.ByUserId));
                    break;
                case CheckTheStack:
                    messages.Add(new StackToCheck(workItem.WorkspaceId, workItem.ProjectId, workItem.Key));
                    break;
                case CloseAsMergedWith closing when workItem.PullRequest is { } own:
                    messages.Add(new ClosePullRequestMergedWith(workItem.WorkspaceId, workItem.ProjectId, workItem.Key, own.Repository, own.Number,
                        closing.Key, closing.PullRequest.Url));
                    break;
                case CheckTheBlockers:
                    messages.Add(new BlockersToCheck(workItem.WorkspaceId, workItem.Id, ABlockerMoved: false));
                    break;
                case MakeItsBranch making:
                    messages.Add(new MakeIntegrationBranch(workItem.WorkspaceId, workItem.ProjectId, workItem.Key, IntegrationBranches.Of(workItem.Key),
                        making.Merging));
                    break;
                case FileAFollowUp filing:
                    messages.AddRange(await FollowUpAsync(project, workItem, filing.Finding, cancellation));
                    break;
                case ReportReview:
                    messages.Add(await ReviewReportAsync(workItem, cancellation));
                    break;
                case SplitInto:
                    messages.AddRange(await SplitAsync(project, workItem, cancellation));
                    break;
                case ChildDone:
                    messages.Add(new ChildWorkItemDone(workItem.WorkspaceId, workItem.ParentId!.Value, workItem.Id));
                    break;
                case FlowStep.QueueToMerge queueing:
                    messages.Add(new QueueForMerge(workItem.WorkspaceId, workItem.ProjectId, workItem.Key, queueing.PullRequest.Repository,
                        queueing.PullRequest.Number, workItem.MergesIntoAnIntegrationBranch ? workItem.IntegrationBranch! : queueing.PullRequest.BaseBranch,
                        queueing.Head));
                    break;
                case OpenRootPullRequest:
                    messages.Add(new OpenIntegrationPullRequest(workItem.WorkspaceId, workItem.ProjectId, workItem.Key,
                        WorkItemRules.TitleOf($"{workItem.Key}: {workItem.Title}"), workItem.IntegrationBranch!,
                        IntegrationPullRequests.BodyOf(workItem, await ChildrenOfAsync(workItem, cancellation))));
                    break;
                case WaitForThePreview waiting:
                    messages.Add(new PreviewWaitRanOut(workItem.WorkspaceId, workItem.Id, waiting.Since).DelayedFor(previews.Value.WaitAtMost));
                    break;
                case ReportRootPullRequest reporting:
                    messages.Add(new PostIntegratedReport(workItem.RequestId, workItem.Key, workItem.IntegrationBranch!,
                        [.. (await ChildrenOfAsync(workItem, cancellation)).Select(c => c.Key)], reporting.PullRequest.Url));
                    break;
            }
        }

        messages.Add(new WorkItemChanged(workItem.WorkspaceId, workItem.ProjectId, project.Key, workItem.Id, workItem.Key));
        if (steps.Count == 0)
        {
            return messages;
        }

        logger.LogInformation("{Key} is {State}{Phase}: {Steps}", workItem.Key, workItem.State,
            workItem.Phase is { } phase ? $" in {phase}" : "", string.Join(", ", steps.Select(s => s.GetType().Name)));
        return messages;
    }

    private async Task<PostReport> ReviewReportAsync(WorkItem workItem, CancellationToken cancellation)
    {
        var (summary, detail) = ReviewReports.Of(workItem.Findings, await ReviewerNamesAsync(workItem, cancellation),
            workItem.WaitingFor == WaitKind.FixRoundsRunOut ? workItem.WaitingBecause : null);
        return new PostReport(workItem.RequestId, workItem.Key, PhaseName.Review, summary, detail, workItem.IsAChild, OfAFollowUp: workItem.IsAFollowUp);
    }

    private async Task<OutgoingMessages> FollowUpAsync(Project project, WorkItem raisedIn, int finding, CancellationToken cancellation)
    {
        var root = await RootOfTheSplitAsync(raisedIn, cancellation);
        if ((root.ValidationModeChosen ?? project.ValidationMode) != ValidationMode.Autonomous)
        {
            return [FollowUpOf(raisedIn, finding, await ReviewerNamesAsync(raisedIn, cancellation))];
        }

        var followUp = WorkItemFollowUp.Of(raisedIn, root, finding, await WorkItemNumbers.TakeAsync(db, project.Id, 1, cancellation), Now);
        db.WorkItems.Add(followUp);
        var messages = await MessagesForAsync(followUp, followUp.Begin(await FlowOfAsync(project.Id, cancellation), Now), cancellation);
        if (raisedIn.Review.HearFollowUpMade(finding, followUp.Key).Count > 0)
        {
            messages.Add(await ReviewReportAsync(raisedIn, cancellation));
        }

        if (root.State != WorkItemState.Done && root.PullRequest is { State: PullRequestState.Open, IntoDefaultBranch: true } open)
        {
            messages.Add(new KeepTheIssueOpenOnMerge(root.WorkspaceId, root.ProjectId, root.Key, open.Repository, open.Number, root.Request));
        }

        logger.LogInformation("{Key}'s Finding {Finding} is a follow-up made {FollowUp}, a root of its Request", raisedIn.Key, finding, followUp.Key);
        return messages;
    }

    private async Task<OutgoingMessages> ReachedTheMainBranchAsync(WorkItem workItem, CancellationToken cancellation)
    {
        var roots = await RootsOfTheRequestAsync(workItem, cancellation);
        var messages = new OutgoingMessages
        {
            new WorkItemReachedMainBranch(workItem.Id, workItem.WorkspaceId, workItem.RequestId, workItem.Key, RequestRoots.Done(roots)),
            new BlockingRequestMoved(workItem.WorkspaceId, workItem.ProjectId, workItem.RequestId, HeadMoved: false),
            new FollowedUpWorkMerged(workItem.WorkspaceId, workItem.Id),
        };
        if (RequestRoots.LastStillOpen(roots) is { PullRequest: { State: PullRequestState.Open, IntoDefaultBranch: true } open } last)
        {
            messages.Add(new NameTheIssueToClose(last.WorkspaceId, last.ProjectId, last.Key, open.Repository, open.Number, last.Request));
        }

        return messages;
    }

    private async Task<bool> OtherRootsStillOpenAsync(WorkItem root, CancellationToken cancellation) =>
        (await RootsOfTheRequestAsync(root, cancellation)).Any(r => r.Id != root.Id && r.State != WorkItemState.Done);

    private async Task<IReadOnlyList<WorkItem>> RootsOfTheRequestAsync(WorkItem workItem, CancellationToken cancellation)
    {
        var requestId = workItem.RequestId;
        var saved = await db.WorkItems.AsNoTracking().Where(w => w.RequestId == requestId && w.ParentId == null).ToListAsync(cancellation);
        return [.. db.WorkItems.Local.Where(w => w.RequestId == requestId && w.ParentId == null).Concat(saved).DistinctBy(w => w.Id)];
    }

    private async Task<WorkItem> RootOfTheSplitAsync(WorkItem workItem, CancellationToken cancellation) =>
        workItem.ParentId is { } rootId
            ? db.WorkItems.Local.SingleOrDefault(w => w.Id == rootId) ?? await db.WorkItems.AsNoTracking().SingleAsync(w => w.Id == rootId, cancellation)
            : workItem;

    private async Task<FollowUpInBrief?> FollowUpInBriefAsync(WorkItem workItem, CancellationToken cancellation)
    {
        if (workItem is not { FollowsUp: { } raisedInId, FollowsUpFinding: { } number })
        {
            return null;
        }

        var raisedIn = db.WorkItems.Local.SingleOrDefault(w => w.Id == raisedInId)
            ?? await db.WorkItems.AsNoTracking().Include(w => w.Findings).SingleAsync(w => w.Id == raisedInId, cancellation);
        var finding = raisedIn.Findings.Single(f => f.Number == number);
        return new FollowUpInBrief(raisedIn.Key, number, finding.Title, finding.Detail, finding.Place, finding.Reason);
    }

    private async Task<OutgoingMessages> SplitAsync(Project project, WorkItem root, CancellationToken cancellation)
    {
        var count = root.Split.ChildrenOfThePlan.Count;
        var last = await WorkItemNumbers.TakeAsync(db, project.Id, count, cancellation);
        var children = root.Split.Children(last - count + 1, Now);
        db.WorkItems.AddRange(children);
        var keys = children.ToDictionary(c => c.Id, c => c.Key);
        var messages = new OutgoingMessages
        {
            new PostSplitReport(root.RequestId, root.Key,
                [.. children.Select(c => new ChildInTheSplit(c.Key, c.Title, [.. c.BlockedBy.Select(id => keys[id])]))]),
            new MakeIntegrationBranch(root.WorkspaceId, root.ProjectId, root.Key, root.IntegrationBranch!),
        };
        foreach (var child in children)
        {
            messages.AddRange(await MessagesForAsync(child, [], cancellation));
        }

        logger.LogInformation("{Key} is split into {Children}", root.Key, string.Join(", ", children.Select(c => c.Key)));
        return messages;
    }

    private async Task<PartOfASplit?> PartOfASplitAsync(WorkItem child, CancellationToken cancellation)
    {
        if (child.ParentId is not { } rootId)
        {
            return null;
        }

        var root = db.WorkItems.Local.SingleOrDefault(w => w.Id == rootId)
            ?? await db.WorkItems.AsNoTracking().SingleAsync(w => w.Id == rootId, cancellation);
        var saved = await db.WorkItems.AsNoTracking().Where(w => w.ParentId == rootId).ToListAsync(cancellation);
        var siblings = db.WorkItems.Local.Where(w => w.ParentId == rootId)
            .Concat(saved)
            .DistinctBy(w => w.Id)
            .Where(w => w.Id != child.Id)
            .OrderBy(w => w.PlaceInPlan);
        return new PartOfASplit(root.Key, root.Title, child.PlaceInPlan ?? 0, child.Covers ?? "", child.AcceptanceCriteria,
            [.. siblings.Select(s => new SiblingInBrief(s.Key, s.Title, child.BlockedBy.Contains(s.Id)))], child.IntegrationBranch);
    }

    public async Task<IReadOnlyList<WorkItem>> ChildrenOfAsync(WorkItem root, CancellationToken cancellation)
    {
        var saved = await db.WorkItems.AsNoTracking().Where(w => w.ParentId == root.Id).ToListAsync(cancellation);
        return [.. db.WorkItems.Local.Where(w => w.ParentId == root.Id).Concat(saved).DistinctBy(w => w.Id).OrderBy(w => w.PlaceInPlan)];
    }

    private async Task<string?> RootKeyOfAsync(WorkItem workItem, CancellationToken cancellation) =>
        workItem.ParentId is { } parentId
            ? db.WorkItems.Local.SingleOrDefault(w => w.Id == parentId)?.Key
                ?? await db.WorkItems.AsNoTracking().Where(w => w.Id == parentId).Select(w => w.Key).SingleOrDefaultAsync(cancellation)
            : null;

    private static FileFollowUp FollowUpOf(WorkItem workItem, int number, IReadOnlyDictionary<Guid, string> reviewerNames)
    {
        var finding = workItem.Findings.Single(f => f.Number == number);
        var followUp = ReviewReports.FollowUpOf(finding, NameOf(finding, reviewerNames), workItem.Key);
        return new FileFollowUp(workItem.WorkspaceId, workItem.RequestId, workItem.Id, workItem.Key, number, followUp.Title, followUp.Body);
    }

    private static string NameOf(Finding finding, IReadOnlyDictionary<Guid, string> reviewerNames) =>
        finding.ReviewerId is { } reviewerId ? reviewerNames.GetValueOrDefault(reviewerId, "Reviewer") : "Reviewer";

    private async Task<IReadOnlyDictionary<Guid, string>> ReviewerNamesAsync(WorkItem workItem, CancellationToken cancellation) =>
        await db.Agents.AsNoTracking().Where(a => a.ProjectId == workItem.ProjectId).ToDictionaryAsync(a => a.Id, a => a.Name, cancellation);

    private async Task<StartRun> StartRunAsync(Project project, WorkItem workItem, StartRunOf start, CancellationToken cancellation)
    {
        var phase = await db.Phases.AsNoTracking().SingleAsync(p => p.ProjectId == project.Id && p.Name == start.Phase, cancellation);
        var agents = await db.Agents.AsNoTracking().Where(a => a.ProjectId == project.Id).ToListAsync(cancellation);
        var agent = agents.Single(a => a.Id == start.AgentId);
        var reviewsFixRounds = await db.Phases.AsNoTracking()
            .Where(p => p.ProjectId == project.Id && p.Name == PhaseName.Review)
            .Select(p => (int?)p.FixRounds)
            .SingleOrDefaultAsync(cancellation) ?? FlowOfAProject.DefaultFixRounds;
        return new StartRun(
            start.RunId,
            workItem.WorkspaceId,
            project.Id,
            workItem.Id,
            phase.Name,
            agent.Id,
            agent.Level,
            agent.PinnedVendor,
            project.VendorOrder,
            phase.Sandbox,
            workItem.DelegatingUserId!.Value,
            Priority.None,
            Briefs.For(new BriefOfARun(project, workItem, phase, agent, start.Step, PanelOf(workItem, start, agents), start.ResolvingConflictOf,
                DiscussionOf(workItem, start, phase, agents), ReviewOf(workItem, start, phase, reviewsFixRounds, agents),
                await PartOfASplitAsync(workItem, cancellation), await IntegrationOfAsync(workItem, start, cancellation),
                start.Phase is PhaseName.Implement or PhaseName.Review ? await BuildsOnAsync(workItem, cancellation) : null,
                await FollowUpInBriefAsync(workItem, cancellation))),
            RunLimits.DefaultRetryLimit,
            workItem.Key,
            project.PackageHosts,
            start.Step,
            start.Step == PatternStep.Triage ? [.. FindingsTriagedBy(workItem, start).Select(f => f.Number)] : null,
            workItem.MergesIntoAnIntegrationBranch ? workItem.IntegrationBranch : null,
            start.Phase == PhaseName.Integrate ? await BranchesAnIntegratorAlsoPushesAsync(workItem, cancellation) : null,
            start.Phase == PhaseName.Showcase ? workItem.ShowcasingAddress : null,
            project.Knowledge is not null);
    }

    private async Task<IntegrationInBrief?> IntegrationOfAsync(WorkItem workItem, StartRunOf start, CancellationToken cancellation)
    {
        if (start.Phase != PhaseName.Integrate)
        {
            return null;
        }

        var blocking = workItem.IsAChild ? [] : (await BlockersOfAsync(workItem, cancellation)).Where(b => !b.Merged).Select(b => b.Branch).ToList();
        if (workItem.PullRequest is not { } pullRequest && blocking.Count == 0)
        {
            return null;
        }

        return new IntegrationInBrief(workItem.PullRequest?.Url, OwnBranches.Of(workItem.Key, start.RunId),
            workItem.MergesIntoAnIntegrationBranch ? workItem.IntegrationBranch! : "HEAD", OnTheRoot: !workItem.IsAChild, blocking);
    }

    private async Task<IReadOnlyList<string>?> BuildsOnAsync(WorkItem workItem, CancellationToken cancellation) =>
        workItem.IsAChild || workItem.BlockedByRequests.Count == 0
            ? null
            : [.. (await BlockersOfAsync(workItem, cancellation)).Where(b => !b.Merged).Select(b => b.Key)];

    private async Task<IReadOnlyList<string>> BranchesAnIntegratorAlsoPushesAsync(WorkItem workItem, CancellationToken cancellation)
    {
        var rootId = workItem.ParentId ?? workItem.Id;
        var root = db.WorkItems.Local.SingleOrDefault(w => w.Id == rootId)
            ?? await db.WorkItems.AsNoTracking().SingleAsync(w => w.Id == rootId, cancellation);
        var children = await ChildrenOfAsync(root, cancellation);
        return
        [
            .. children.Select(c => c.Key).Prepend(root.Key)
                .Select(key => OwnBranches.Of(key, Guid.Empty))
                .Where(branch => branch != OwnBranches.Of(workItem.Key, Guid.Empty)),
        ];
    }

    private static IEnumerable<Finding> FindingsTriagedBy(WorkItem workItem, StartRunOf start) =>
        workItem.Findings.Where(f => f.Round == start.Round && f.SettledAs is null).OrderBy(f => f.Number);

    private static ReviewInBrief? ReviewOf(
        WorkItem workItem, StartRunOf start, Phase phase, int reviewsFixRounds, IReadOnlyList<Agent> agents)
    {
        var names = agents.ToDictionary(a => a.Id, a => a.Name);
        FindingInBrief InBrief(Finding f) => new(f.Number, f.Round, NameOf(f, names), f.Title, f.Detail, f.Blocking, f.Place,
            f.SettledAs is { } settledAs ? Settlements.NameOf(settledAs) : null, f.Reason, f.FixRound);
        var fixRounds = reviewsFixRounds + workItem.FixRoundsGranted;
        var pullRequest = workItem.PullRequest?.Url;
        return (start.Phase, start.Step) switch
        {
            (PhaseName.Review, PatternStep.Panel or PatternStep.Solo or PatternStep.Triage) => new ReviewInBrief(
                start.Round,
                start.Step == PatternStep.Triage ? [.. FindingsTriagedBy(workItem, start).Select(InBrief)] : [],
                [.. workItem.Findings.Where(f => f.Round < start.Round).OrderBy(f => f.Number).Select(InBrief)],
                workItem.FixRounds,
                fixRounds,
                pullRequest,
                [.. phase.PanelAgentIds.Select(id => names.GetValueOrDefault(id)).OfType<string>()]),
            (PhaseName.Implement, _) when start.Round > 0 => new ReviewInBrief(
                start.Round,
                [.. workItem.Findings.Where(f => f.FixRound == start.Round).OrderBy(f => f.Number).Select(InBrief)],
                [],
                start.Round,
                fixRounds,
                pullRequest,
                []),
            _ => null,
        };
    }

    private static IReadOnlyList<PanelRun> PanelOf(WorkItem workItem, StartRunOf start, IReadOnlyList<Agent> agents) =>
        start.Step switch
        {
            PatternStep.Panel => [.. agents.Where(a => a.Id != start.AgentId && workItem.RunsUnderWay.Any(r => r.AgentId == a.Id && r.Step == PatternStep.Panel))
                .Select(a => new PanelRun(null, a.Name, null))],
            PatternStep.Synthesis => [.. workItem.Runs
                .Where(r => r.Phase == start.Phase && r.Step == PatternStep.Panel && (r.Outcome is not null || r.GoneOnWithout))
                .OrderBy(r => r.PlaceInStep)
                .Select(r => new PanelRun(r.RunId, agents.SingleOrDefault(a => a.Id == r.AgentId)?.Name ?? "A Planner", r.GoneOnWithout ? null : r.Outcome))],
            _ => [],
        };

    private static DiscussionRound? DiscussionOf(WorkItem workItem, StartRunOf start, Phase phase, IReadOnlyList<Agent> agents) =>
        start.Step switch
        {
            PatternStep.Comment => new DiscussionRound(start.Round, phase.DiscussionRounds, workItem.Discussion.PlanUnderDiscussion(start.Phase).RunId, []),
            PatternStep.Revision => new DiscussionRound(start.Round, phase.DiscussionRounds, workItem.Discussion.PlanUnderDiscussion(start.Phase).RunId,
            [
                .. workItem.Runs
                    .Where(r => r.Phase == start.Phase && r.Step == PatternStep.Comment && r.Round == start.Round && (r.Outcome is not null || r.GoneOnWithout))
                    .OrderBy(r => r.PlaceInStep)
                    .Select(r => new PanelRun(r.RunId, agents.SingleOrDefault(a => a.Id == r.AgentId)?.Name ?? "A Planner", r.GoneOnWithout ? null : r.Outcome)),
            ]),
            _ => null,
        };

    private IQueryable<WorkItem> WithItsRunsAndPhaseEnds() =>
        db.WorkItems.Include(w => w.Runs).Include(w => w.PhaseEnds).Include(w => w.Findings);
}
