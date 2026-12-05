using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using static Sofa.Flow.WorkItems.FlowStep;

namespace Sofa.Flow.WorkItems;

public sealed class WorkItemReview(WorkItem workItem)
{
    public UsersDecision GrantOneMoreFixRound(Guid byUserId, FlowOfAProject flow, DateTimeOffset now)
    {
        if (!FixRoundsRanOut)
        {
            return UsersDecision.Refused($"{workItem.Key} has no fixes left open past its fix round limit.");
        }

        workItem.FixRoundsGranted++;
        return UsersDecision.Taken([.. workItem.StopAwaiting(), .. StartAFixRound(flow, now)]);
    }

    public UsersDecision LeaveFixesAsIs(Guid byUserId, FlowOfAProject flow, DateTimeOffset now)
    {
        if (!FixRoundsRanOut)
        {
            return UsersDecision.Refused($"{workItem.Key} has no fixes left open past its fix round limit.");
        }

        var leftAsIs = workItem.Findings.Where(f => f.IsAFixStillOpen).OrderBy(f => f.Number).ToList();
        foreach (var finding in leftAsIs)
        {
            finding.LeaveAsIs(byUserId, workItem.FixRounds, now);
        }

        var lastTriage = workItem.Runs.Where(r => r is { Phase: PhaseName.Review, Step: PatternStep.Triage, Outcome: not null }).OrderBy(r => r.StartedAt).Last();
        return UsersDecision.Taken(
        [
            .. workItem.StopAwaiting(),
            .. leftAsIs.Select(f => new FileAFollowUp(f.Number)),
            .. workItem.Finished(PhaseName.Review, PhaseOutcomes.Reviewed.Name, lastTriage.RunId, flow, now),
        ]);
    }

    public IReadOnlyList<FlowStep> HearFollowUpFiled(int number, string url)
    {
        if (workItem.Findings.SingleOrDefault(f => f.Number == number && f.SettledAs == Settlement.FollowUp) is not { } followUp || followUp.FollowUpUrl == url)
        {
            return [];
        }

        followUp.FollowUpUrl = url;
        return [new ReportReview()];
    }

    public IReadOnlyList<FlowStep> HearFollowUpMade(int number, string key)
    {
        if (workItem.Findings.SingleOrDefault(f => f.Number == number && f.SettledAs == Settlement.FollowUp) is not { } followUp || followUp.FollowUpKey == key)
        {
            return [];
        }

        followUp.FollowUpKey = key;
        return [new ReportReview()];
    }

    internal bool IsAFixRound(Guid runId) => workItem.Runs.SingleOrDefault(r => r.RunId == runId) is { Phase: PhaseName.Implement, Round: > 0 };

    internal bool FixRoundsRanOut => workItem.State == WorkItemState.AwaitsUser && workItem.WaitingFor == WaitKind.FixRoundsRunOut;

    internal int NextReviewRound => workItem.Runs.Where(r => r.Phase == PhaseName.Review).Select(r => r.Round).DefaultIfEmpty(0).Max() + 1;

    internal void KeepTheFindingsOf(WorkItemRun run, RunEnded ended, DateTimeOffset now)
    {
        if (run.Phase != PhaseName.Review)
        {
            return;
        }

        if (run.Step is PatternStep.Panel or PatternStep.Solo)
        {
            foreach (var raised in ended.Findings ?? [])
            {
                workItem.Findings.Add(new Finding
                {
                    WorkItemId = workItem.Id,
                    Number = workItem.Findings.Select(f => f.Number).DefaultIfEmpty(0).Max() + 1,
                    Round = run.Round,
                    RaisedByRunId = run.RunId,
                    ReviewerId = run.AgentId,
                    Title = raised.Title.Trim(),
                    Detail = raised.Detail.Trim(),
                    Blocking = raised.Blocking,
                    File = string.IsNullOrWhiteSpace(raised.File) ? null : raised.File.Trim(),
                    FromLine = raised.FromLine,
                    ToLine = raised.ToLine ?? raised.FromLine,
                    RaisedAt = now,
                });
            }
        }

        if (run.Step == PatternStep.Triage)
        {
            foreach (var settlement in ended.Settlements ?? [])
            {
                if (workItem.Findings.SingleOrDefault(f => f.Number == settlement.Finding && f.Round == run.Round && f.SettledAs is null) is { } finding
                    && Settlements.Named(settlement.As) is { } settledAs)
                {
                    finding.SettleByTheTriage(settledAs, settlement.Reason, run.RunId, now);
                }
            }
        }
    }

    internal List<FlowStep> ReviewersEnded(PhaseName phase, int round, FlowOfAProject flow, DateTimeOffset now) =>
        workItem.Findings.Any(f => f.Round == round && f.SettledAs is null)
            ? workItem.StartStep(phase, PatternStep.Triage, [flow.PhaseOf(phase).Cast], now, round)
            : workItem.Finished(phase, PhaseOutcomes.Reviewed.Name, workItem.OfTheStep.Last(r => r.Outcome is not null).RunId, flow, now);

    internal List<FlowStep> Triaged(WorkItemRun triage, FlowOfAProject flow, DateTimeOffset now)
    {
        List<FlowStep> filing =
        [
            .. workItem.Findings.Where(f => f.SettledByRunId == triage.RunId && f.SettledAs == Settlement.FollowUp)
                .OrderBy(f => f.Number)
                .Select(f => new FileAFollowUp(f.Number)),
        ];
        var openFixes = workItem.Findings.Count(f => f.IsAFixStillOpen);
        if (openFixes == 0 || workItem.PullRequest is { } merged && workItem.Merge.MergedWhereItGoes(merged))
        {
            return [.. filing, .. workItem.Finished(triage.Phase, PhaseOutcomes.Reviewed.Name, triage.RunId, flow, now)];
        }

        if (workItem.FixRounds < flow.PhaseOf(triage.Phase).FixRounds + workItem.FixRoundsGranted)
        {
            return [.. filing, .. StartAFixRound(flow, now)];
        }

        workItem.State = WorkItemState.AwaitsUser;
        return
        [
            .. filing,
            new ReportReview(),
            workItem.Await(Guid.CreateVersion7(), WaitKind.FixRoundsRunOut, WhyTheFixRoundsRanOut(openFixes), workItem.PullRequestUrl ?? workItem.RequestUrl, now),
        ];
    }

    internal List<FlowStep> StartAFixRound(FlowOfAProject flow, DateTimeOffset now)
    {
        workItem.FixRounds++;
        foreach (var fix in workItem.Findings.Where(f => f.IsAFixStillOpen))
        {
            fix.FixRound = workItem.FixRounds;
        }

        return
        [
            new EnterPhase(PhaseName.Implement),
            .. workItem.StartStep(PhaseName.Implement, PatternStep.Solo, [flow.PhaseOf(PhaseName.Implement).Cast], now, workItem.FixRounds),
        ];
    }

    internal string WhyTheFixRoundsRanOut(int open) =>
        open == 1
            ? $"Its Review left 1 fix open after {FixRoundsSaid(workItem.FixRounds)}, its limit: give it one more round, or leave it as is as a follow-up."
            : $"Its Review left {open} fixes open after {FixRoundsSaid(workItem.FixRounds)}, its limit: give them one more round, or leave them as is as follow-ups.";

    public static string FixRoundsSaid(int rounds) => rounds == 1 ? "1 fix round" : $"{rounds} fix rounds";
}
