using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Notices;
using Sofa.Notices.Budgets;
using Sofa.Notices.Data;
using Sofa.Notices.Inbox;

namespace Sofa.Notices.Usage;

public static class UsageCounts
{
    public static async Task<IReadOnlyList<InboxItem>?> CountRunAsync(NoticesDb db, RunEnded ended, DateTimeOffset now, CancellationToken cancellation)
    {
        if (UsageRules.FiguresOf(ended) is not { } figures || !await CountOnceAsync(db, ended.RunId, now, cancellation))
        {
            return null;
        }

        var day = UsageRules.DayOf(ended, now);
        foreach (var (by, subjectId) in UsageRules.SubjectsOf(ended))
        {
            await AddAsync(db, ended.WorkspaceId, day, by, subjectId, figures, cancellation);
        }

        return await BudgetSpending.WarnAsync(db, ended.WorkspaceId, ended.RunnerId!.Value, ended.RunId, day, figures.Cost, now, cancellation);
    }

    public static async Task<bool> CountPreviewAsync(NoticesDb db, CountPreviewOpened opened, DateTimeOffset now, CancellationToken cancellation)
    {
        if (!await CountOnceAsync(db, opened.OpeningId, now, cancellation))
        {
            return false;
        }

        await AddAsync(db, opened.WorkspaceId, UsageRules.DayOf(opened.At), UsageBreakdown.Project, opened.ProjectId, UsageRules.OnePreviewOpened, cancellation);
        return true;
    }

    private static async Task<bool> CountOnceAsync(NoticesDb db, Guid id, DateTimeOffset now, CancellationToken cancellation)
    {
        if (await db.Counted.FindAsync([id], cancellation) is not null)
        {
            return false;
        }

        db.Counted.Add(new Counted { Id = id, At = now });
        return true;
    }

    private static async Task AddAsync(
        NoticesDb db, Guid workspaceId, DateOnly day, UsageBreakdown by, Guid subjectId, UsageFigures figures, CancellationToken cancellation)
    {
        var kept = await db.UsageDays.SingleOrDefaultAsync(
            d => d.WorkspaceId == workspaceId && d.Day == day && d.KeptBy == by && d.SubjectId == subjectId, cancellation);
        if (kept is null)
        {
            db.UsageDays.Add(new UsageDay { Id = Guid.CreateVersion7(), WorkspaceId = workspaceId, Day = day, KeptBy = by, SubjectId = subjectId, Figures = figures });
            return;
        }

        kept.Figures = UsageRules.Plus(kept.Figures, figures);
    }
}
