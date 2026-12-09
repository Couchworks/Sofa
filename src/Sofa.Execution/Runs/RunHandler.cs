using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Execution.Data;

namespace Sofa.Execution.Runs;

public static class RunHandler
{
    public static async Task Handle(
        StartRun command, ExecutionDb db, RunChanges changes, TimeProvider time, ILogger<StartRun> logger, CancellationToken cancellation)
    {
        if (await db.Runs.AsNoTracking().AnyAsync(r => r.Id == command.RunId, cancellation))
        {
            return;
        }

        if (RunRules.ProblemWith(command) is { } problem)
        {
            logger.LogError("Execution can't queue Run {RunId}: {Problem}", command.RunId, problem);
            return;
        }

        var run = Run.From(command, time.GetUtcNow());
        await changes.QueueAsync(run, cancellation);
        logger.LogInformation("Run {RunId} of Agent {AgentId} at {Level} waits for a Runner of User {UserId} of {Vendors}, at Priority {Priority}",
            run.Id, run.AgentId, run.Level, run.DelegatingUserId, run.PinnedVendor?.ToString() ?? string.Join(", ", run.VendorOrder), run.Priority);
    }

    public static async Task<RunAnswer> Handle(
        FinishRun command,
        ExecutionDb db,
        RunChanges changes,
        RunsInContainers containers,
        RecordsContributions records,
        ILogger<FinishRun> logger,
        CancellationToken cancellation)
    {
        if (await RunOfItsAgentAsync(db, command.RunId, command.AgentId, cancellation) is not { } run)
        {
            return NoSuchRun;
        }

        if (run.State != RunState.Running)
        {
            return RunAnswer.Refused(RunRefusal.NotNow, RunRules.WhyItCannotEnd(run));
        }

        if (RunRules.ProblemWith(command, run.Phase, run.Step, run.FindingsToSettle, run.PreviewAddress, run.KeepsKnowledge) is { } problem)
        {
            return RunAnswer.Refused(RunRefusal.Invalid, problem);
        }

        var attachments = new List<AttachmentCopied>();
        foreach (var path in command.AttachmentPaths)
        {
            switch (await containers.CopyOutAsync(run.Id, path, cancellation))
            {
                case CopiedOut.Copied copied:
                    attachments.Add(copied.Attachment);
                    break;
                case CopiedOut.Refused refused:
                    return RunAnswer.Refused(RunRefusal.Invalid, refused.Why);
            }
        }

        var outcome = PhaseOutcomes.Named(run.Phase, run.Step, command.Outcome)!.Name;
        await records.KeepAsync(run, outcome, command.Contribution, attachments, cancellation);
        var settlements = RunRules.SettlementsOf(command);
        var children = RunRules.ChildrenOf(command);
        var checks = ShowcaseRules.ChecksOf(command);
        var proposals = RunRules.ProposalsOf(command);
        var (ended, finished) = await changes.ChangeAsync(run.Id,
            (r, now) => r.Finish(outcome, now, command.Findings, settlements, children, checks, proposals), cancellation);
        if (!finished)
        {
            logger.LogWarning("Run {RunId}'s Contribution is kept, but the Run ended otherwise before it finished: it is {State}",
                run.Id, ended?.State);
            return RunAnswer.Refused(RunRefusal.NotNow, RunRules.WhyItCannotEnd(ended!));
        }

        containers.EndedByItsAgent(run.Id);
        return RunAnswer.Done(run.Id);
    }

    public static async Task<RunAnswer> Handle(
        EndRunWithQuestion command, ExecutionDb db, RunChanges changes, RunsInContainers containers, CancellationToken cancellation)
    {
        if (await RunOfItsAgentAsync(db, command.RunId, command.AgentId, cancellation) is null)
        {
            return NoSuchRun;
        }

        if (RunRules.ProblemWith(command) is { } problem)
        {
            return RunAnswer.Refused(RunRefusal.Invalid, problem);
        }

        var (run, asked) = await changes.ChangeAsync(command.RunId,
            (r, now) => r.EndWithQuestion(command.QuestionId, command.Question.Trim(), now), cancellation);
        if (!asked)
        {
            return RunAnswer.Refused(RunRefusal.NotNow, RunRules.WhyItCannotEnd(run!));
        }

        containers.EndedByItsAgent(command.RunId);
        return RunAnswer.Done(command.RunId);
    }

    private static Task<Run?> RunOfItsAgentAsync(ExecutionDb db, Guid runId, Guid agentId, CancellationToken cancellation) =>
        db.Runs.AsNoTracking().SingleOrDefaultAsync(r => r.Id == runId && r.AgentId == agentId, cancellation);

    private static RunAnswer NoSuchRun => RunAnswer.Refused(RunRefusal.NotFound, "Sofa has no such Run.");

    private static Task<bool> IsOfTheWorkspaceAsync(ExecutionDb db, Guid runId, Guid workspaceId, CancellationToken cancellation) =>
        db.Runs.AnyAsync(r => r.Id == runId && r.WorkspaceId == workspaceId, cancellation);

    private static RunAnswer NoSuchRunOfTheWorkspace => RunAnswer.Refused(RunRefusal.NotFound, "The Workspace has no such Run.");

    public static async Task<RunAnswer> Handle(
        StopRun command, ExecutionDb db, RunChanges changes, RunsInContainers containers, CancellationToken cancellation)
    {
        if (!await IsOfTheWorkspaceAsync(db, command.RunId, command.WorkspaceId, cancellation))
        {
            return NoSuchRunOfTheWorkspace;
        }

        var (run, stopped) = await changes.ChangeAsync(command.RunId,
            (r, now) => r.Stop("Stopped by a User.", now), cancellation);
        if (!stopped)
        {
            return RunAnswer.Refused(RunRefusal.NotNow, RunRules.WhyItCannotEnd(run!));
        }

        await containers.StopAsync(command.RunId, cancellation);
        return RunAnswer.Done(command.RunId);
    }

    public static async Task<RunAnswer> Handle(
        RetryRun command, ExecutionDb db, RunChanges changes, ILogger<RetryRun> logger, CancellationToken cancellation)
    {
        if (!await IsOfTheWorkspaceAsync(db, command.RunId, command.WorkspaceId, cancellation))
        {
            return NoSuchRunOfTheWorkspace;
        }

        var (run, retried) = await changes.RetryForAUserAsync(command.RunId, command.ByUserId, cancellation);
        if (!retried)
        {
            return RunAnswer.Refused(RunRefusal.NotNow, RunRules.WhyItIsNotRetried(run!));
        }

        logger.LogInformation("User {UserId} retried Run {RunId} as Run {RetryId}", command.ByUserId, run!.Id, run.RetriedBy);
        return RunAnswer.Done(run.RetriedBy!.Value);
    }
}
