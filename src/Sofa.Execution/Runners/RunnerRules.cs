using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;

namespace Sofa.Execution.Runners;

public static class RunnerRules
{
    public const string WorkerVolumePrefix = "sofa-worker-";

    public static string WorkerVolumeOf(Guid runnerId) => $"{WorkerVolumePrefix}{runnerId}";

    public static string? ProblemWith(CreateRunner command) =>
        NameProblem(command.Name)
        ?? RunsAtOnceProblem(command.Kind, command.Vendor, command.RunsAtOnce)
        ?? command.Kind switch
        {
            RunnerKind.Subscription when command.ApiKeyId is not null =>
                "A subscription Runner signs in on its Worker and holds no API key.",
            RunnerKind.ApiKey when command.ApiKeyId is null =>
                "An API key Runner needs its API key.",
            _ => null,
        };

    public static string? NameProblem(string? name) =>
        string.IsNullOrWhiteSpace(name) ? "A Runner needs a name."
        : name.Trim().Length > RunnerLimits.LongestName ? $"A Runner's name has at most {RunnerLimits.LongestName} characters."
        : null;

    public static string? RunsAtOnceProblem(RunnerKind kind, Vendor vendor, int runsAtOnce) =>
        RunnerLimits.FixedRunsAtOnce(kind, vendor) is { } fixedAt
            ? runsAtOnce == fixedAt
                ? null
                : $"An {vendor} subscription Runner runs one Run at once: its sign-in's refresh token rotates, and two Runs at once could sign it out."
            : runsAtOnce is >= 1 and <= RunnerLimits.MostRunsAtOnce
                ? null
                : $"A Runner runs 1 to {RunnerLimits.MostRunsAtOnce} Runs at once.";

    public static bool IsSeenBy(Runner runner, Guid userId, IReadOnlyCollection<Guid> teamIds, bool isAdmin) =>
        runner.Owner.Kind == RunnerOwnerKind.User
            ? runner.OwnerUserId == userId
            : isAdmin || teamIds.Contains(runner.OwnerTeamId!.Value);
}
