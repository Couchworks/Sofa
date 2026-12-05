using Sofa.Contracts.Flow;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.Flow.WorkItems;

public static class StackAccept
{
    public static StackDecision Accept(WorkItem upper, IReadOnlyList<WorkItem> below, string head, Guid byUserId, DateTimeOffset now)
    {
        var unmerged = below.Where(w => w.State != WorkItemState.Done).ToList();
        if (unmerged.Where(w => !w.Validate.WaitsForItsMergeHere).Select(w => w.Key).ToList() is { Count: > 0 } notWaiting)
        {
            var wait = notWaiting.Count == 1 ? "doesn't" : "don't";
            return StackDecision.Refused(
                $"{upper.Key} can't be accepted yet: {WorkItemValidate.Together(notWaiting)}, below it in its Stack, {wait} wait for Validation.");
        }

        var acceptedWithIt = unmerged.Where(w => w.Validate.Accept is null && w.State != WorkItemState.QueuedToMerge).ToList();
        var accepted = upper.Validate.AcceptAt(head, byUserId, now, [.. acceptedWithIt.Select(w => w.Key)]);
        if (accepted.Refusal is { } refusal)
        {
            return StackDecision.Refused(refusal);
        }

        List<FlowStep> closingTheirIssues = upper.PullRequest is { } pullRequest
            ? [.. acceptedWithIt.Select(w => new CloseTheIssueOnMerge(pullRequest, w.Request))]
            : [];
        return new StackDecision(null,
        [
            new WorkItemSteps(upper, [.. accepted.Steps, .. closingTheirIssues]),
            .. acceptedWithIt.Select(w => new WorkItemSteps(w, w.Validate.AcceptWith(upper.Key, byUserId, now))),
        ]);
    }
}
