using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Flow;
using Sofa.Flow.Data;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace Sofa.Flow.WorkItems;

public static class WorkItemHandler
{
    [RequiresEagerTransaction]
    public static async Task<OutgoingMessages> Handle(
        OpenWorkItem command, FlowDb db, WorkItemMoves moves, ILogger<OpenWorkItem> logger, CancellationToken cancellation)
    {
        if (await db.WorkItems.AnyAsync(w => w.RequestId == command.RequestId, cancellation))
        {
            logger.LogInformation("Flow already has a Work Item for Request {RequestId}", command.RequestId);
            return [];
        }

        var project = await db.Projects.AsNoTracking()
            .SingleOrDefaultAsync(p => p.Id == command.ProjectId && p.WorkspaceId == command.WorkspaceId, cancellation);
        if (project is null)
        {
            logger.LogWarning("Opened no Work Item for Request {RequestId}: Workspace {WorkspaceId} has no Project {ProjectId}",
                command.RequestId, command.WorkspaceId, command.ProjectId);
            return [];
        }

        var number = await WorkItemNumbers.TakeAsync(db, project.Id, 1, cancellation);
        var workItem = new WorkItem
        {
            Id = Guid.CreateVersion7(),
            WorkspaceId = project.WorkspaceId,
            ProjectId = project.Id,
            Number = number,
            Key = WorkItem.KeyOf(project.Key, number),
            Title = WorkItemRules.TitleOf(command.Title),
            RequestId = command.RequestId,
            RequestRepository = command.Request.Repository,
            RequestNumber = command.Request.Number,
            RequestUrl = command.Request.Url,
            DelegatingUserId = command.DelegatingUserId,
            OpenedAt = moves.Now,
            ValidationModeChosen = command.ValidationMode,
            Corrects = command.Corrects,
            BlockedByRequests = command.Corrects is { } correcting ? [correcting] : [],
        };
        var steps = workItem.Begin(await moves.FlowOfAsync(project.Id, cancellation), moves.Now);
        var outgoing = await moves.MessagesForAsync(workItem, steps, cancellation);
        db.WorkItems.Add(workItem);
        if (command.Corrects is { } correctedRequest && await moves.FirstRootOfAsync(project.WorkspaceId, correctedRequest, cancellation) is { } corrected)
        {
            outgoing.Add(new WorkItemChanged(corrected.WorkspaceId, corrected.ProjectId, project.Key, corrected.Id, corrected.Key));
        }

        logger.LogInformation("Opened Work Item {Key} for Request {Repository}#{Number}, delegated by {DelegatingUserId}",
            workItem.Key, workItem.RequestRepository, workItem.RequestNumber, workItem.DelegatingUserId?.ToString() ?? "no one yet");
        return outgoing;
    }
}
