using System.Globalization;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Notices;
using Sofa.Notices.Data;
using Sofa.Notices.Usage;

namespace Sofa.Notices.Budgets;

public static class BudgetHandler
{
    public static async Task<RunnerAnswer> Handle(
        SetRunnerBudget command,
        NoticesDb db,
        ExecutionRunners execution,
        IdentityTeams identity,
        TimeProvider time,
        ILogger<SetRunnerBudget> logger,
        CancellationToken cancellation)
    {
        var runner = (await execution.RunnersOfAsync(command.WorkspaceId, cancellation)).SingleOrDefault(r => r.Id == command.RunnerId);
        if (runner is null)
        {
            return RunnerAnswer.Refused(RunnerRefusal.NotFound, "The Workspace has no such Runner.");
        }

        var standing = await identity.StandingOfAsync(command.ByUserId, command.WorkspaceId, cancellation);
        if (runner.Owner.WhyTheyMayNotChange(command.ByUserId, standing.IsAdmin) is { } notTheirs)
        {
            return RunnerAnswer.Refused(RunnerRefusal.NotTheirs, notTheirs);
        }

        if (BudgetRules.ProblemWith(command.MonthlyBudget) is { } problem)
        {
            return RunnerAnswer.Refused(RunnerRefusal.Invalid, problem);
        }

        var kept = await db.RunnerBudgets.FindAsync([runner.Id], cancellation);
        if (command.MonthlyBudget is not { } monthlyBudget)
        {
            if (kept is not null)
            {
                db.RunnerBudgets.Remove(kept);
            }

            logger.LogInformation("Runner {RunnerId} has no monthly budget now", runner.Id);
            return RunnerAnswer.Done(runner.Id);
        }

        if (kept is null)
        {
            db.RunnerBudgets.Add(new RunnerBudget
            {
                RunnerId = runner.Id, WorkspaceId = command.WorkspaceId, RunnerName = runner.Name, Owner = runner.Owner, MonthlyBudget = monthlyBudget,
            });
        }
        else
        {
            var month = BudgetRules.MonthOf(UsageRules.DayOf(time.GetUtcNow()));
            kept.RunnerName = runner.Name;
            kept.Change(monthlyBudget, month, await BudgetSpending.SpentAsync(db, command.WorkspaceId, runner.Id, month, cancellation));
        }

        logger.LogInformation("Runner {RunnerId} has a monthly budget of ${Budget} now", runner.Id, monthlyBudget.ToString(CultureInfo.InvariantCulture));
        return RunnerAnswer.Done(runner.Id);
    }
}
