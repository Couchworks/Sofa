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
        if (UsageRules.FiguresOf(ended) is not { } figures || !await CountOnceAsync(db, ended.RunId, now, cancellation, byVendorAndModel: ended.Vendor is not null))
        {
            return null;
        }

        var day = UsageRules.DayOf(ended, now);
        foreach (var subject in UsageRules.SubjectsOf(ended))
        {
            await AddAsync(db, ended.WorkspaceId, day, subject, figures, cancellation);
        }

        return await BudgetSpending.WarnAsync(db, ended.WorkspaceId, ended.RunnerId!.Value, ended.RunId, day, figures.Cost, now, cancellation);
    }

    public static async Task<bool> CountByVendorAndModelAsync(NoticesDb db, RunEnded ended, DateTimeOffset now, CancellationToken cancellation)
    {
        if (ended.Vendor is null || UsageRules.FiguresOf(ended) is not { } figures
            || await db.Counted.FindAsync([ended.RunId], cancellation) is not { ByVendorAndModel: false } counted)
        {
            return false;
        }

        counted.ByVendorAndModel = true;
        foreach (var subject in UsageRules.NamedSubjectsOf(ended))
        {
            await AddAsync(db, ended.WorkspaceId, UsageRules.DayOf(ended, now), subject, figures, cancellation);
        }

        return true;
    }

    public static async Task<bool> CountPreviewAsync(NoticesDb db, CountPreviewOpened opened, DateTimeOffset now, CancellationToken cancellation)
    {
        if (!await CountOnceAsync(db, opened.OpeningId, now, cancellation))
        {
            return false;
        }

        await AddAsync(db, opened.WorkspaceId, UsageRules.DayOf(opened.At), UsageSubject.Of(UsageBreakdown.Project, opened.ProjectId), UsageRules.OnePreviewOpened, cancellation);
        return true;
    }

    private static async Task<bool> CountOnceAsync(NoticesDb db, Guid id, DateTimeOffset now, CancellationToken cancellation, bool byVendorAndModel = false)
    {
        if (await db.Counted.FindAsync([id], cancellation) is not null)
        {
            return false;
        }

        db.Counted.Add(new Counted { Id = id, At = now, ByVendorAndModel = byVendorAndModel });
        return true;
    }

    private static async Task AddAsync(
        NoticesDb db, Guid workspaceId, DateOnly day, UsageSubject subject, UsageFigures figures, CancellationToken cancellation)
    {
        var kept = await db.UsageDays.SingleOrDefaultAsync(d => d.WorkspaceId == workspaceId && d.Day == day && d.KeptBy == subject.By
            && d.SubjectId == subject.Id && d.SubjectName == subject.Name, cancellation);
        if (kept is null)
        {
            db.UsageDays.Add(new UsageDay
            {
                Id = Guid.CreateVersion7(), WorkspaceId = workspaceId, Day = day, KeptBy = subject.By,
                SubjectId = subject.Id, SubjectName = subject.Name, Figures = figures,
            });
            return;
        }

        kept.Figures = UsageRules.Plus(kept.Figures, figures);
    }
}
