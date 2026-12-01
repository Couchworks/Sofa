using Microsoft.EntityFrameworkCore;
using Sofa.Flow.Data;

namespace Sofa.Flow.WorkItems;

public static class WorkItemNumbers
{
    private static readonly string TakeTheNext = $$"""
        update {{FlowDb.Schema}}.projects set last_work_item_number = last_work_item_number + {0}
        where id = {1}
        returning last_work_item_number as "Value"
        """;

    public static async Task<int> TakeAsync(FlowDb db, Guid projectId, int count, CancellationToken cancellation) =>
        (await db.Database.SqlQueryRaw<int>(TakeTheNext, count, projectId).ToListAsync(cancellation)).Single();
}
