using Sofa.Contracts.Execution;
using Sofa.Execution.Data;
using Sofa.Execution.Runs;

namespace Sofa.Execution.Runners;

public static class RunnerHandler
{
    public static Task<RunnerAnswer> Handle(
        CreateRunner command, ExecutionDb db, TimeProvider time, ILogger<CreateRunner> logger, CancellationToken cancellation) =>
        CreateAsync(command, RunnerOwner.User(command.UserId), db, time, logger, cancellation);

    public static async Task<RunnerAnswer> Handle(
        CreateTeamRunner command,
        ExecutionDb db,
        IdentityTeams identity,
        TimeProvider time,
        ILogger<CreateRunner> logger,
        CancellationToken cancellation)
    {
        if (!(await identity.StandingOfAsync(command.ByUserId, command.WorkspaceId, cancellation)).IsAdmin)
        {
            return RunnerAnswer.Refused(RunnerRefusal.NotTheirs, "Only an Admin adds a team Runner.");
        }

        if (await identity.TheWorkspacesTeamAsync(command.WorkspaceId, cancellation) is not { } team)
        {
            return RunnerAnswer.Refused(RunnerRefusal.Invalid, "The Workspace has no Team.");
        }

        var runner = new CreateRunner(command.RunnerId, command.WorkspaceId, command.Name, RunnerKind.ApiKey, command.Vendor,
            command.ByUserId, command.RunsAtOnce, command.ApiKeyId);
        return await CreateAsync(runner, RunnerOwner.Team(team.Id), db, time, logger, cancellation);
    }

    public static async Task<RunnerAnswer> Handle(
        LimitRunsAtOnce command, ExecutionDb db, IdentityTeams identity, CancellationToken cancellation)
    {
        var runner = await db.Runners.FindAsync([command.RunnerId], cancellation);
        if (runner is null || runner.WorkspaceId != command.WorkspaceId)
        {
            return RunnerAnswer.Refused(RunnerRefusal.NotFound, "The Workspace has no such Runner.");
        }

        var standing = await identity.StandingOfAsync(command.ByUserId, command.WorkspaceId, cancellation);
        if (runner.Owner.WhyTheyMayNotChange(command.ByUserId, standing.IsAdmin) is { } notTheirs)
        {
            return RunnerAnswer.Refused(RunnerRefusal.NotTheirs, notTheirs);
        }

        if (RunnerRules.RunsAtOnceProblem(runner.Kind, runner.Vendor, command.RunsAtOnce) is { } problem)
        {
            return RunnerAnswer.Refused(RunnerRefusal.Invalid, problem);
        }

        runner.RunsAtOnce = command.RunsAtOnce;
        return RunnerAnswer.Done(runner.Id);
    }

    private static async Task<RunnerAnswer> CreateAsync(
        CreateRunner command, RunnerOwner owner, ExecutionDb db, TimeProvider time, ILogger<CreateRunner> logger, CancellationToken cancellation)
    {
        if (await db.Runners.FindAsync([command.RunnerId], cancellation) is { } existing)
        {
            return existing.WorkspaceId == command.WorkspaceId && existing.Owner == owner
                ? RunnerAnswer.Done(existing.Id)
                : RunnerAnswer.Refused(RunnerRefusal.Invalid, "Another Runner has that id.");
        }

        if (RunnerRules.ProblemWith(command) is { } problem)
        {
            return RunnerAnswer.Refused(RunnerRefusal.Invalid, problem);
        }

        var runner = new Runner
        {
            Id = command.RunnerId,
            WorkspaceId = command.WorkspaceId,
            Name = command.Name.Trim(),
            Kind = command.Kind,
            Vendor = command.Vendor,
            OwnerUserId = owner.Kind == RunnerOwnerKind.User ? owner.Id : null,
            OwnerTeamId = owner.Kind == RunnerOwnerKind.Team ? owner.Id : null,
            RunsAtOnce = command.RunsAtOnce,
            ApiKeyId = command.ApiKeyId,
            WorkerVolume = command.Kind == RunnerKind.Subscription ? RunnerRules.WorkerVolumeOf(command.RunnerId) : null,
            CreatedAt = time.GetUtcNow(),
        };
        db.Runners.Add(runner);
        logger.LogInformation("Added {Kind} Runner {RunnerId} for {OwnerKind} {OwnerId} in Workspace {WorkspaceId}",
            runner.Kind, runner.Id, runner.Owner.Kind, runner.Owner.Id, runner.WorkspaceId);
        return RunnerAnswer.Done(runner.Id);
    }
}
