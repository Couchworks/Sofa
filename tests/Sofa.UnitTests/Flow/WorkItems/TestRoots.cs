using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;

namespace Sofa.UnitTests.Flow.WorkItems;

public abstract class TestRoots : TestWorkItems
{
    protected static readonly string Head = new('a', 40);
    protected static readonly Guid Bo = Guid.NewGuid();
    protected static readonly DateTimeOffset Later = Now.AddMinutes(10);
    protected static readonly Guid Workspace = Guid.NewGuid();
    protected static readonly Guid Project = Guid.NewGuid();
    protected static readonly WorkItemPullRequest IntoMain = IntoTheMainBranch;
    protected static readonly WorkItemPullRequest Merged = IntoMain with { State = PullRequestState.Merged };

    protected static WorkItem Root(int number, params WorkItem[] blockedBy) => new()
    {
        Id = Guid.NewGuid(),
        WorkspaceId = Workspace,
        ProjectId = Project,
        Number = number,
        Key = $"WEB-{number}",
        Title = $"Request {number}",
        RequestId = Guid.NewGuid(),
        RequestRepository = "acme/web",
        RequestNumber = 40 + number,
        RequestUrl = $"https://github.com/acme/web/issues/{40 + number}",
        DelegatingUserId = Ada,
        OpenedAt = Now,
        BlockedByRequests = [.. blockedBy.Select(b => b.RequestId)],
    };

    protected static BlockingRequest[] AsBlockers(params WorkItem[] roots) => [.. roots.Select(BlockingRequest.Of)];

    protected static IReadOnlyList<FlowStep> Planned(WorkItem root, FlowOfAProject flow, IReadOnlyList<PlannedChild>? children = null)
    {
        root.Begin(flow, Now);
        root.HearRunEnded(Finishing(root, "small"), flow, Now);
        return root.HearRunEnded(Finishing(root, "planned", children), flow, Now);
    }

    protected static WorkItem BuiltOn(int number, FlowOfAProject flow, params WorkItem[] blockers)
    {
        var root = Root(number, blockers);
        Planned(root, flow);
        root.Blocks.Hear(AsBlockers(blockers), false, flow, Now);
        root.Blocks.HearItsBranchMade([], flow, Now);
        return root;
    }

    protected static IReadOnlyList<FlowStep> Showcase(WorkItem root, FlowOfAProject flow) => ShowcasedAt(root, Head, flow);

    protected static WorkItem AwaitingItsBranch(params PlannedChild[] children)
    {
        var blocker = InValidate(Root(4), Gated);
        var root = Root(5, blocker);
        Planned(root, Gated, children);
        root.Blocks.Hear(AsBlockers(blocker), false, Gated, Now);
        return root;
    }

    protected static WorkItem InValidate(WorkItem root, FlowOfAProject flow)
    {
        InImplementOnTheSmallTrack(root, flow);
        Showcase(root, flow);
        return root;
    }

    protected static WorkItem MergedRoot(int number)
    {
        var root = InValidate(Root(number), Autonomous);
        root.Merge.HearPullRequest(Merged, Now);
        return root;
    }
}
