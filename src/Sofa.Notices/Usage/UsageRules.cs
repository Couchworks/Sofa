using Sofa.Contracts.Execution;
using Sofa.Contracts.Notices;

namespace Sofa.Notices.Usage;

public static class UsageRules
{
    public static readonly UsageFigures Nothing = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

    public static readonly IReadOnlyList<UsageBreakdown> KeptByName = [UsageBreakdown.Vendor, UsageBreakdown.Model];

    public static readonly UsageFigures OnePreviewOpened = Nothing with { PreviewsOpened = 1 };

    public static UsageFigures? FiguresOf(RunEnded ended) =>
        ended.RunnerId is null ? null
        : ended.Figures is not { } figures ? Nothing with { Runs = 1, RunsWithoutFigures = 1, Screenshots = ended.Screenshots }
        : new UsageFigures(
            1,
            0,
            figures.DurationMs,
            figures.Models.Sum(model => model.Input),
            figures.Models.Sum(model => model.Output),
            figures.Models.Sum(model => model.CacheRead),
            figures.Models.Sum(model => model.CacheWritten),
            figures.Cost,
            ended.Screenshots,
            0,
            figures.Unpriced ? 1 : 0);

    public static IReadOnlyList<UsageSubject> SubjectsOf(RunEnded ended) =>
    [
        .. new (UsageBreakdown By, Guid? Id)[]
            {
                (UsageBreakdown.Project, ended.ProjectId),
                (UsageBreakdown.Agent, ended.AgentId),
                (UsageBreakdown.Runner, ended.RunnerId),
            }
            .Where(subject => subject.Id is not null)
            .Select(subject => UsageSubject.Of(subject.By, subject.Id!.Value)),
        .. NamedSubjectsOf(ended),
    ];

    public static IReadOnlyList<UsageSubject> NamedSubjectsOf(RunEnded ended) =>
    [
        .. new (UsageBreakdown By, string? Name)[]
            {
                (UsageBreakdown.Vendor, ended.Vendor?.ToString()),
                (UsageBreakdown.Model, ended.Model),
            }
            .Where(subject => subject.Name is not null)
            .Select(subject => UsageSubject.Named(subject.By, subject.Name!)),
    ];

    public static DateOnly DayOf(RunEnded ended, DateTimeOffset heardAt) => DayOf(ended.EndedAt ?? heardAt);

    public static DateOnly DayOf(DateTimeOffset at) => DateOnly.FromDateTime(at.UtcDateTime);

    public static UsageFigures Plus(UsageFigures left, UsageFigures right) => new(
        left.Runs + right.Runs,
        left.RunsWithoutFigures + right.RunsWithoutFigures,
        left.DurationMs + right.DurationMs,
        left.InputTokens + right.InputTokens,
        left.OutputTokens + right.OutputTokens,
        left.CacheReadTokens + right.CacheReadTokens,
        left.CacheWrittenTokens + right.CacheWrittenTokens,
        left.Cost + right.Cost,
        left.Screenshots + right.Screenshots,
        left.PreviewsOpened + right.PreviewsOpened,
        left.RunsWithoutPrice + right.RunsWithoutPrice);

    public static string? ProblemWith(DateOnly from, DateOnly to) =>
        to < from ? "A period ends on or after the day it starts." : null;

    public static bool MayBreakDownBy(UsageBreakdown by, WorkspaceStanding standing) => by != UsageBreakdown.Team || standing.IsAdmin;

    public static UsageBreakdown KeptBy(UsageBreakdown by) => by == UsageBreakdown.Team ? UsageBreakdown.Runner : by;

    public static UsageReport ReportOf(
        DateOnly from,
        DateOnly to,
        UsageBreakdown by,
        IEnumerable<UsageDay> days,
        IReadOnlyDictionary<Guid, RunnerOwner> runnerOwners,
        Guid userId,
        WorkspaceStanding standing)
    {
        var rows = days
            .Where(day => by is not (UsageBreakdown.Runner or UsageBreakdown.Team) || SeesRunner(day.SubjectId, runnerOwners, userId, standing))
            .GroupBy(day => (Id: by == UsageBreakdown.Team ? TeamOf(day.SubjectId, runnerOwners) : KeptByName.Contains(by) ? null : day.SubjectId, day.SubjectName))
            .Select(subject => new UsageRow(subject.Key.Id, subject.Select(day => day.Figures).Aggregate(Nothing, Plus), NameOf(subject.Key.SubjectName)))
            .OrderByDescending(row => row.Figures.Cost)
            .ThenByDescending(row => row.Figures.Runs)
            .ToList();
        return new UsageReport(from, to, by, rows, rows.Select(row => row.Figures).Aggregate(Nothing, Plus));
    }

    private static string? NameOf(string subjectName) => subjectName.Length == 0 ? null : subjectName;

    private static bool SeesRunner(Guid runnerId, IReadOnlyDictionary<Guid, RunnerOwner> owners, Guid userId, WorkspaceStanding standing) =>
        standing.IsAdmin
        || owners.GetValueOrDefault(runnerId) switch
        {
            { Kind: RunnerOwnerKind.User } owner => owner.Id == userId,
            { Kind: RunnerOwnerKind.Team } owner => standing.TeamIds.Contains(owner.Id),
            _ => false,
        };

    private static Guid? TeamOf(Guid runnerId, IReadOnlyDictionary<Guid, RunnerOwner> owners) =>
        owners.GetValueOrDefault(runnerId) is { Kind: RunnerOwnerKind.Team } owner ? owner.Id : null;
}
