using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;

namespace Sofa.Flow.Reports;

public static class ReviewReports
{
    public static FollowUpIssue FollowUpOf(Finding finding, string reviewerName, string workItemKey)
    {
        var where = finding.File is { } file
            ? $"\n\n**Where:** `{file}`{finding.Place![file.Length..]}"
            : "";
        return new FollowUpIssue(finding.Title,
            $"{finding.Detail.Trim()}{where}\n\nRaised by the {reviewerName} in the Review of {workItemKey}, whose triage made it a follow-up: {finding.Reason}");
    }

    public static (string Summary, string Detail) Of(
        IReadOnlyList<Finding> findings, IReadOnlyDictionary<Guid, string> reviewerNames, string? waitingBecause)
    {
        var said = new List<string>();
        var followUps = findings.Where(f => f.SettledAs == Settlement.FollowUp).OrderBy(f => f.Number).ToList();
        if (followUps.Count > 0)
        {
            var filed = followUps.Where(f => f.FollowUpUrl is not null).Select(f => f.FollowUpUrl!).ToList();
            var made = followUps.Where(f => f.FollowUpKey is not null).Select(f => f.FollowUpKey!).ToList();
            var stillBeingFiled = followUps.Count - filed.Count - made.Count;
            said.Add(
                (followUps.Count == 1 ? "Review made 1 Finding a follow-up" : $"Review made {followUps.Count} Findings follow-ups")
                + (filed.Count > 0 ? $", filed as {Together(filed)}" : "")
                + (made.Count > 0 ? $", made {(made.Count == 1 ? "Work Item" : "Work Items")} {Together(made)} of this Request" : "")
                + (stillBeingFiled > 0 && filed.Count + made.Count > 0 ? $", {stillBeingFiled} still being filed" : stillBeingFiled > 0 ? ", being filed" : "")
                + ".");
        }

        if (waitingBecause is { Length: > 0 } why)
        {
            said.Add($"Review waits for a User: {char.ToLowerInvariant(why[0])}{why[1..]}");
        }

        var detail = string.Join('\n', findings.OrderBy(f => f.Number).Select(f => LineOf(f, reviewerNames)));
        return (string.Join(' ', said), detail);
    }

    private static string LineOf(Finding finding, IReadOnlyDictionary<Guid, string> reviewerNames)
    {
        var raised = new List<string>
        {
            $"round {finding.Round}",
            $"by the {(finding.ReviewerId is { } id ? reviewerNames.GetValueOrDefault(id, "Reviewer") : "Reviewer")}",
        };
        if (finding.Blocking)
        {
            raised.Add("blocking");
        }

        if (finding.Place is { } place)
        {
            raised.Add($"at {place}");
        }

        var settled = finding.SettledAs switch
        {
            Settlement.Fix when finding.FixRound is { } fixRound => $"fix, made in fix round {fixRound}. {finding.Reason}",
            Settlement.Fix => $"fix, still open. {finding.Reason}",
            Settlement.FollowUp when finding.FollowUpUrl is { } url => $"follow-up, {url}. {finding.Reason}",
            Settlement.FollowUp when finding.FollowUpKey is { } key => $"follow-up, Work Item {key}. {finding.Reason}",
            Settlement.FollowUp => $"follow-up, being filed. {finding.Reason}",
            Settlement.Dismiss => $"dismissed. {finding.Reason}",
            _ => "not settled yet.",
        };
        return $"- **Finding {finding.Number}: {finding.Title}** ({string.Join(", ", raised)}): {settled}";
    }

    private static string Together(IReadOnlyList<string> all) =>
        all.Count == 1 ? all[0] : $"{string.Join(", ", all.Take(all.Count - 1))} and {all[^1]}";
}
