using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;
using Sofa.Contracts.Knowledge;
using Sofa.Contracts.Notices;
using Sofa.Notices.Data;
using Wolverine;

namespace Sofa.Notices.Inbox;

public static class InboxHandler
{
    public static async Task<OutgoingMessages> Handle(
        RequestAwaitingDelegation awaiting, NoticesDb db, TimeProvider time, ILogger<RequestAwaitingDelegation> logger, CancellationToken cancellation)
    {
        if (await db.InboxItems.AnyAsync(i => i.Kind == InboxItemKind.RequestAwaitingDelegation && i.SubjectId == awaiting.RequestId, cancellation))
        {
            return [];
        }

        var item = InboxRules.ItemFor(awaiting, time.GetUtcNow());
        db.InboxItems.Add(item);
        logger.LogInformation("Put {Repository}#{Number} in the Inbox of Workspace {WorkspaceId}'s Admins: it waits for a delegating User",
            awaiting.Request.Repository, awaiting.Request.Number, awaiting.WorkspaceId);
        return [InboxRules.ChangeOf(item)];
    }

    public static async Task<OutgoingMessages> Handle(
        WorkItemAwaitsUser awaits, NoticesDb db, ILogger<WorkItemAwaitsUser> logger, CancellationToken cancellation)
    {
        var heard = await db.HeardWaits.FindAsync([awaits.WaitId], cancellation);
        if (heard is null)
        {
            db.HeardWaits.Add(new HeardWait { WaitId = awaits.WaitId, WorkspaceId = awaits.WorkspaceId });
        }

        if (!InboxRules.StillAwaited(heard))
        {
            logger.LogInformation("Kept {Key} out of the Inbox: its wait {WaitId} was settled before Notices heard it", awaits.WorkItemKey, awaits.WaitId);
            return [];
        }

        var item = InboxRules.ItemFor(awaits);
        if (await db.InboxItems.AnyAsync(i => i.Kind == item.Kind && i.SubjectId == awaits.WaitId, cancellation))
        {
            return [];
        }

        db.InboxItems.Add(item);
        logger.LogInformation("Put {Key} in the Inbox of User {UserId}: {Kind}", awaits.WorkItemKey, awaits.UserId, item.Kind);
        return [InboxRules.ChangeOf(item)];
    }

    public static Task<OutgoingMessages> Handle(WorkItemNoLongerAwaitsUser settled, NoticesDb db, CancellationToken cancellation) =>
        SettleAsync(settled.WaitId, settled.WorkspaceId, settled.At, db, cancellation);

    public static async Task<OutgoingMessages> Handle(
        ProposalAwaitsUser awaits, NoticesDb db, ILogger<ProposalAwaitsUser> logger, CancellationToken cancellation)
    {
        var heard = await db.HeardWaits.FindAsync([awaits.ProposalId], cancellation);
        if (heard is null)
        {
            db.HeardWaits.Add(new HeardWait { WaitId = awaits.ProposalId, WorkspaceId = awaits.WorkspaceId });
        }

        if (!InboxRules.StillAwaited(heard)
            || await db.InboxItems.AnyAsync(i => i.Kind == InboxItemKind.Proposal && i.SubjectId == awaits.ProposalId, cancellation))
        {
            return [];
        }

        var item = InboxRules.ItemFor(awaits);
        db.InboxItems.Add(item);
        logger.LogInformation("Put {Heading} of {Key} in the Inbox of Project {ProjectKey}'s Users", awaits.Heading, awaits.WorkItemKey, awaits.ProjectKey);
        return [InboxRules.ChangeOf(item)];
    }

    public static Task<OutgoingMessages> Handle(ProposalNoLongerAwaitsUser settled, NoticesDb db, CancellationToken cancellation) =>
        SettleAsync(settled.ProposalId, settled.WorkspaceId, settled.At, db, cancellation);

    public static async Task<OutgoingMessages> Handle(
        PublishAwaitsAdmin awaits, NoticesDb db, ILogger<PublishAwaitsAdmin> logger, CancellationToken cancellation)
    {
        var heard = await db.HeardWaits.FindAsync([awaits.PublishId], cancellation);
        if (heard is null)
        {
            db.HeardWaits.Add(new HeardWait { WaitId = awaits.PublishId, WorkspaceId = awaits.WorkspaceId });
        }

        if (!InboxRules.StillAwaited(heard)
            || await db.InboxItems.AnyAsync(i => i.Kind == InboxItemKind.PublishRefused && i.SubjectId == awaits.PublishId, cancellation))
        {
            return [];
        }

        var item = InboxRules.ItemFor(awaits);
        db.InboxItems.Add(item);
        logger.LogInformation("Put {Key}'s Publish {PublishId} in the Inbox of Workspace {WorkspaceId}'s Admins: {Why}",
            awaits.WorkItemKey, awaits.PublishId, awaits.WorkspaceId, awaits.Why);
        return [InboxRules.ChangeOf(item)];
    }

    public static Task<OutgoingMessages> Handle(PublishNoLongerAwaitsAdmin settled, NoticesDb db, CancellationToken cancellation) =>
        SettleAsync(settled.PublishId, settled.WorkspaceId, settled.At, db, cancellation);

    private static async Task<OutgoingMessages> SettleAsync(Guid waitId, Guid workspaceId, DateTimeOffset at, NoticesDb db, CancellationToken cancellation)
    {
        var heard = await db.HeardWaits.FindAsync([waitId], cancellation);
        var heardSettled = InboxRules.Settled(heard, waitId, workspaceId, at);
        if (heard is null)
        {
            db.HeardWaits.Add(heardSettled);
        }

        var items = await db.InboxItems
            .Where(i => i.SubjectId == waitId && i.WorkspaceId == workspaceId && i.SettledAt == null)
            .ToListAsync(cancellation);
        foreach (var item in items)
        {
            item.SettledAt = at;
        }

        var changed = new OutgoingMessages();
        changed.AddRange(items.Select(InboxRules.ChangeOf).Distinct());
        return changed;
    }
}
