using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Sofa.Flow.Data;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace Sofa.Flow.Labels;

public static class LabelEndpoints
{
    public static IEndpointRouteBuilder MapLabels(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/workspaces/{workspaceId:guid}/labels", Add);
        endpoints.MapPost("/workspaces/{workspaceId:guid}/labels", Add);
        return endpoints;
    }

    public static async Task Add(string name, FlowDb db, IMessageBus bus, CancellationToken cancellation)
    {
        db.Names.Add(name);
        await db.SaveChangesAsync(cancellation);
        await bus.PublishAsync(new LabelRenamed(name));
    }

    public static async Task Rename(RenameLabel rename, IDbContextOutbox<FlowDb> outbox, CancellationToken cancellation)
    {
        outbox.DbContext.Names.Remove(rename.From);
        outbox.DbContext.Names.Add(rename.To);
        await outbox.PublishAsync(new LabelRenamed(rename.To));
        await outbox.SaveChangesAndFlushMessagesAsync(cancellation);
    }
}
