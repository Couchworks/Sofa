using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.Flow.WorkItems;

public sealed class WorkItemShowcase(WorkItem workItem)
{
    private const int ShortCommit = 7;

    public ValidationGuide? Guide => Guides.LastOrDefault();

    public IReadOnlyList<ValidationGuide> EarlierGuides => Guides.SkipLast(1).ToList();

    private IEnumerable<ValidationGuide> Guides =>
        workItem.Runs.OrderBy(r => r.EndedAt).Select(r => r.Guide).OfType<ValidationGuide>();

    private bool HasBeenShowcased => workItem.Runs.Any(r => r.Phase == PhaseName.Showcase);

    private bool AwaitsAUserOverItsPreview => workItem.State == WorkItemState.AwaitsUser && workItem.WaitingFor == WaitKind.PreviewNotReady;

    internal bool ComesAfter(PhaseName phase, FlowOfAProject flow) =>
        !workItem.IsAChild && flow.Showcases && (phase is PhaseName.Implement or PhaseName.Review || HeadMovedSinceShowcased);

    private bool HeadMovedSinceShowcased => workItem.Head is { } head && head != workItem.ShowcasingCommit;

    internal List<FlowStep> Enter(FlowOfAProject flow, DateTimeOffset now) =>
        [new EnterPhase(PhaseName.Showcase), .. AwaitThePreview(flow, now, failedCounts: true)];

    public IReadOnlyList<FlowStep> HearHead(string commit, FlowOfAProject flow, DateTimeOffset now)
    {
        if (workItem.IsAChild || commit == workItem.Head)
        {
            return [];
        }

        workItem.Head = commit;
        if (workItem.Validate.WaitsForItsMergeHere)
        {
            return workItem.Validate.HearHeadMoved(flow, now);
        }

        if (!flow.Showcases)
        {
            return [];
        }

        return workItem.State switch
        {
            WorkItemState.AwaitsPreview => AwaitThePreview(flow, now, failedCounts: true),
            WorkItemState.AwaitsUser when AwaitsAUserOverItsPreview => [.. workItem.StopAwaiting(), .. AwaitThePreview(flow, now, failedCounts: true)],
            WorkItemState.AwaitsPullRequest when HasBeenShowcased => Enter(flow, now),
            _ => [],
        };
    }

    public IReadOnlyList<FlowStep> HearPreview(WorkItemPreview preview, FlowOfAProject flow, DateTimeOffset now)
    {
        if (!workItem.HearPreview(preview) || workItem.State != WorkItemState.AwaitsPreview)
        {
            return [];
        }

        workItem.Head ??= preview.Commit;
        return preview.Commit == workItem.Head ? AwaitThePreview(flow, now, failedCounts: true) : [];
    }

    public IReadOnlyList<FlowStep> HearTheWaitRanOut(DateTimeOffset since, TimeSpan waitedAtMost, DateTimeOffset now)
    {
        if (workItem.State != WorkItemState.AwaitsPreview || workItem.AwaitingPreviewSince != since)
        {
            return [];
        }

        return AwaitAUser($"No Preview of {Named(workItem.Head)} came within {Lasting(waitedAtMost)}. Retry to wait for it again, or go on without a Preview.",
            workItem.PullRequestUrl ?? workItem.RequestUrl, now);
    }

    public UsersDecision Retry(FlowOfAProject flow, DateTimeOffset now) =>
        AwaitsAUserOverItsPreview
            ? UsersDecision.Taken([.. workItem.StopAwaiting(), .. AwaitThePreview(flow, now, failedCounts: false)])
            : UsersDecision.Refused($"{workItem.Key} waits for no Preview to retry.");

    public UsersDecision GoOnWithout(FlowOfAProject flow, DateTimeOffset now) =>
        AwaitsAUserOverItsPreview
            ? UsersDecision.Taken([.. workItem.StopAwaiting(), .. StartTheShowcaser(null, flow, now)])
            : UsersDecision.Refused($"{workItem.Key} waits for no Preview to go on without.");

    internal void KeepTheGuideOf(WorkItemRun run, RunEnded ended)
    {
        if (run.Phase != PhaseName.Showcase)
        {
            return;
        }

        run.Checks = [.. ended.Checks ?? []];
        run.ShowcasedCommit = workItem.ShowcasingCommit;
        run.ShowcasedAddress = workItem.ShowcasingAddress;
    }

    private List<FlowStep> AwaitThePreview(FlowOfAProject flow, DateTimeOffset now, bool failedCounts)
    {
        workItem.Phase = PhaseName.Showcase;
        if (workItem.Head is { } head && workItem.Preview is { } preview && preview.Commit == head)
        {
            if (preview.State == PreviewState.Ready)
            {
                return StartTheShowcaser(preview.Address, flow, now);
            }

            if (failedCounts)
            {
                return AwaitAUser($"The Preview of {Named(head)} failed: {preview.Description ?? "its deployment failed"}. "
                    + "Retry once it deploys again, or go on without a Preview.", preview.LogUrl ?? workItem.PullRequestUrl ?? workItem.RequestUrl, now);
            }
        }

        workItem.State = WorkItemState.AwaitsPreview;
        workItem.Step = null;
        var since = OnTheMicrosecondPostgresKeeps(now);
        workItem.AwaitingPreviewSince = since;
        return [new WaitForThePreview(since)];
    }

    private List<FlowStep> StartTheShowcaser(string? address, FlowOfAProject flow, DateTimeOffset now)
    {
        workItem.ShowcasingCommit = workItem.Head;
        workItem.ShowcasingAddress = address;
        workItem.AwaitingPreviewSince = null;
        return workItem.StartStep(PhaseName.Showcase, PatternStep.Solo, [flow.PhaseOf(PhaseName.Showcase).Cast], now);
    }

    private List<FlowStep> AwaitAUser(string why, string url, DateTimeOffset now)
    {
        workItem.State = WorkItemState.AwaitsUser;
        workItem.AwaitingPreviewSince = null;
        return [workItem.Await(Guid.CreateVersion7(), WaitKind.PreviewNotReady, why, url, now)];
    }

    private static DateTimeOffset OnTheMicrosecondPostgresKeeps(DateTimeOffset moment) =>
        moment.AddTicks(-(moment.Ticks % TimeSpan.TicksPerMicrosecond));

    private static string Lasting(TimeSpan waited) =>
        waited.TotalMinutes >= 1 ? $"{(int)Math.Round(waited.TotalMinutes)} minutes" : $"{(int)Math.Round(waited.TotalSeconds)} seconds";

    private static string Named(string? commit) => commit is { Length: > ShortCommit } ? commit[..ShortCommit] : commit ?? "its head";
}
